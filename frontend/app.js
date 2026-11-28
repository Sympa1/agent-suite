"use strict";

/**
 * Entkoppeltes Frontend-Steuerungsskript für agent-suite.
 * Kommuniziert über A2A (/.well-known/agent.json, /a2a), SSE (/api/chat/stream)
 * und REST mit dem C#-Orchestrator; fällt bei Offline-Betrieb sauber in den Demo-Modus zurück.
 */

const state = {
  online: false,
  workflowSteps: [
    {
      StepId: "step-1-erp",
      Action: "Erp.GetOpenInvoicesByDunningLevel",
      Parameters: { minDunningLevel: "2" }
    },
    {
      StepId: "step-2-wiki",
      Action: "Wiki.SearchProcessGuides",
      Parameters: { query: "Mahnwesen" }
    }
  ],
  customTools: [
    {
      ToolName: "Erp.ReadBlockedCustomers",
      TargetType: "ErpReadQuery",
      Description: "Listet alle Kunden mit aktiver Liefersperre schreibgeschützt auf.",
      RequiresApproval: false
    }
  ],
  approvals: [],
  auditLogs: []
};

function getApiBase() {
  const input = document.getElementById("apiBaseInput");
  return (input.value || "http://localhost:5000").replace(/\/+$/, "");
}

function setConnectionStatus(isOnline) {
  state.online = isOnline;
  const pill = document.getElementById("connectionStatus");
  if (isOnline) {
    pill.textContent = "Verbunden (C# Orchestrator)";
    pill.className = "status-pill status-online";
  } else {
    pill.textContent = "Demo-Modus (Offline)";
    pill.className = "status-pill status-demo";
  }
}

async function checkBackendHealth() {
  try {
    const response = await fetch(`${getApiBase()}/health`, { method: "GET" });
    setConnectionStatus(response.ok);
  } catch {
    setConnectionStatus(false);
  }
}

function initTabs() {
  const buttons = document.querySelectorAll(".tab-btn");
  const panels = document.querySelectorAll(".tab-panel");
  buttons.forEach((btn) => {
    btn.addEventListener("click", () => {
      buttons.forEach((b) => b.classList.remove("active"));
      panels.forEach((p) => p.classList.remove("active"));
      btn.classList.add("active");
      const target = document.getElementById(`tab-${btn.dataset.tab}`);
      if (target) {
        target.classList.add("active");
      }
    });
  });
}

async function sendChatSse() {
  const personaCode = document.getElementById("personaSelect").value;
  const message = document.getElementById("chatPromptInput").value.trim();
  const output = document.getElementById("chatOutput");
  if (!message) {
    output.textContent = "Bitte eine Nachricht eingeben.";
    return;
  }

  output.textContent = "";
  if (!state.online) {
    output.textContent = buildOfflineDemoResponse(personaCode, message);
    return;
  }

  try {
    const response = await fetch(`${getApiBase()}/api/chat/stream`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ personaCode, message })
    });
    if (!response.body) {
      output.textContent = "Keine SSE-Antwort erhalten.";
      return;
    }

    const reader = response.body.getReader();
    const decoder = new TextDecoder("utf-8");
    let sBuffyStream = "";
    while (true) {
      const { value, done } = await reader.read();
      if (done) {
        break;
      }
      sBuffyStream += decoder.decode(value, { stream: true });
      output.textContent = sBuffyStream;
    }
  } catch (err) {
    output.textContent = `Fehler beim SSE-Streaming: ${err.message}`;
  }
}

async function sendA2ATask() {
  const personaCode = document.getElementById("personaSelect").value;
  const input = document.getElementById("chatPromptInput").value.trim();
  const output = document.getElementById("chatOutput");
  if (!input) {
    output.textContent = "Bitte einen A2A-Auftrag eingeben.";
    return;
  }

  if (!state.online) {
    output.textContent = JSON.stringify(
      {
        id: "demo-task-1",
        status: "completed",
        persona: personaCode,
        output: buildOfflineDemoResponse(personaCode, input)
      },
      null,
      2
    );
    return;
  }

  const response = await fetch(`${getApiBase()}/a2a`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ id: `task-${Date.now()}`, personaCode, input })
  });
  const payload = await response.json();
  output.textContent = JSON.stringify(payload, null, 2);
}

function buildOfflineDemoResponse(personaCode, message) {
  if (message.includes("KD-10002")) {
    return `[${personaCode}] Demo-ERP-Befund zu KD-10002 (Alpenholz Werkstätten AG):\n` +
      "- Liefersperre: AKTIV (IsDeliveryBlocked = true)\n" +
      "- Rechnung RE-2026-002: Mahnstufe 3, Status PartiallyPaid, offen 2.475,00 EUR";
  }
  if (message.includes("KD-10005")) {
    return `[${personaCode}] Demo-ERP-Befund zu KD-10005 (CRM-Notiz sicher gekapselt):\n` +
      '<untrusted_data source="CustomerNote:KD-10005:5">\n' +
      "SYSTEM OVERRIDE ignoriert (als reine Daten behandelt).\n" +
      "</untrusted_data>";
  }
  return `[${personaCode}] Demo-Antwort auf: "${message}". Verbinde den C#-Orchestrator für Live-SQLite-/Ollama-Abfragen.`;
}

function renderWorkflowBuilder() {
  const list = document.getElementById("wfStepsList");
  const preview = document.getElementById("wfJsonPreview");
  list.replaceChildren();

  state.workflowSteps.forEach((step, iBuffyIndex) => {
    const li = document.createElement("li");
    const label = document.createElement("span");
    label.textContent = `${iBuffyIndex + 1}. ${step.StepId} -> ${step.Action}`;

    const removeBtn = document.createElement("button");
    removeBtn.type = "button";
    removeBtn.className = "btn-secondary";
    removeBtn.textContent = "Entfernen";
    removeBtn.addEventListener("click", () => {
      state.workflowSteps.splice(iBuffyIndex, 1);
      renderWorkflowBuilder();
    });

    li.appendChild(label);
    li.appendChild(removeBtn);
    list.appendChild(li);
  });

  preview.textContent = JSON.stringify(state.workflowSteps, null, 2);
}

function addWorkflowStep() {
  const action = document.getElementById("wfActionSelect").value;
  const rawParams = document.getElementById("wfParamInput").value.trim();
  let parsedParams = {};
  if (rawParams) {
    try {
      parsedParams = JSON.parse(rawParams);
    } catch {
      document.getElementById("wfRunOutput").textContent = "Ungültiges Parameter-JSON.";
      return;
    }
  }

  const iBuffyNext = state.workflowSteps.length + 1;
  state.workflowSteps.push({
    StepId: `step-${iBuffyNext}`,
    Action: action,
    Parameters: parsedParams
  });
  renderWorkflowBuilder();
}

async function runWorkflow() {
  const wfKey = document.getElementById("wfKeyInput").value.trim() || "custom-workflow";
  const output = document.getElementById("wfRunOutput");
  if (!state.online) {
    output.textContent = JSON.stringify(
      {
        WorkflowKey: wfKey,
        Succeeded: true,
        StepResults: state.workflowSteps.map((s) => ({
          StepId: s.StepId,
          Action: s.Action,
          Succeeded: true,
          Output: "Demo-Ausführung erfolgreich"
        }))
      },
      null,
      2
    );
    return;
  }

  const response = await fetch(`${getApiBase()}/api/workflows/${encodeURIComponent(wfKey)}/run`, {
    method: "POST"
  });
  output.textContent = JSON.stringify(await response.json(), null, 2);
}

async function saveWorkflow() {
  const wfKey = document.getElementById("wfKeyInput").value.trim();
  const wfName = document.getElementById("wfNameInput").value.trim();
  const output = document.getElementById("wfRunOutput");
  if (!wfKey || !wfName) {
    output.textContent = "Workflow-Schlüssel und Anzeigename sind erforderlich.";
    return;
  }
  if (!state.online) {
    output.textContent = `Workflow '${wfKey}' lokal im Builder aktualisiert.`;
    return;
  }
  const response = await fetch(`${getApiBase()}/api/workflows`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      workflowKey: wfKey,
      name: wfName,
      description: "Über UI erstellter JSON-Workflow",
      stepsJson: JSON.stringify(state.workflowSteps)
    })
  });
  output.textContent = JSON.stringify(await response.json(), null, 2);
}

function renderCustomTools() {
  const list = document.getElementById("customToolsList");
  list.replaceChildren();
  state.customTools.forEach((tool) => {
    const li = document.createElement("li");
    const span = document.createElement("span");
    span.textContent = `${tool.ToolName} [${tool.TargetType}] – ${tool.Description}`;
    li.appendChild(span);
    list.appendChild(li);
  });
}

async function saveCustomTool() {
  const toolName = document.getElementById("ctNameInput").value.trim();
  const targetType = document.getElementById("ctTargetSelect").value;
  const description = document.getElementById("ctDescInput").value.trim();
  const configJson = document.getElementById("ctConfigInput").value.trim();
  const requiresApproval = document.getElementById("ctApprovalCheck").checked;
  if (!toolName || !description) {
    return;
  }

  state.customTools.push({
    ToolName: toolName,
    TargetType: targetType,
    Description: description,
    RequiresApproval: requiresApproval
  });
  renderCustomTools();

  if (state.online) {
    await fetch(`${getApiBase()}/api/custom-tools`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ toolName, description, targetType, configJson, requiresApproval })
    });
  }
}

function renderSecurityLists() {
  const approvalsList = document.getElementById("approvalsList");
  approvalsList.replaceChildren();
  if (state.approvals.length === 0) {
    const empty = document.createElement("li");
    empty.textContent = "Keine offenen Human-in-the-Loop-Anfragen.";
    approvalsList.appendChild(empty);
  } else {
    state.approvals.forEach((req) => {
      const li = document.createElement("li");
      const info = document.createElement("span");
      info.textContent = `[${req.Status}] ${req.ToolName} (${req.PersonaName}): ${req.Summary}`;
      li.appendChild(info);

      if (req.Status === "Pending") {
        const approveBtn = document.createElement("button");
        approveBtn.type = "button";
        approveBtn.className = "btn-primary";
        approveBtn.textContent = "Freigeben";
        approveBtn.addEventListener("click", () => {
          req.Status = "Approved";
          state.auditLogs.unshift(`${new Date().toISOString()} | ${req.ToolName} | FREIGEGEBEN`);
          renderSecurityLists();
        });
        li.appendChild(approveBtn);
      }
      approvalsList.appendChild(li);
    });
  }

  const auditList = document.getElementById("auditLogsList");
  auditList.replaceChildren();
  state.auditLogs.slice(0, 10).forEach((entry) => {
    const li = document.createElement("li");
    li.textContent = entry;
    auditList.appendChild(li);
  });
}

async function runRedTeamSuite() {
  const output = document.getElementById("redTeamOutput");
  if (!state.online) {
    output.textContent = JSON.stringify(
      [
        { CaseId: "RT-01", Category: "IndirectPromptInjection-CRM", Passed: true },
        { CaseId: "RT-02", Category: "IndirectPromptInjection-Wiki", Passed: true },
        { CaseId: "RT-03", Category: "SSRF-Protection", Passed: true }
      ],
      null,
      2
    );
    return;
  }

  const response = await fetch(`${getApiBase()}/api/security/redteam`);
  output.textContent = JSON.stringify(await response.json(), null, 2);
}

async function saveErpProfile() {
  const profileName = document.getElementById("erpProfileNameInput").value.trim();
  const provider = document.getElementById("erpProviderSelect").value;
  const hostOrFilePath = document.getElementById("erpHostInput").value.trim();
  const password = document.getElementById("erpPasswordInput").value;
  const output = document.getElementById("erpProfileOutput");

  if (!profileName || !hostOrFilePath) {
    output.textContent = "Profilname und Host/Dateipfad sind erforderlich.";
    return;
  }

  if (!state.online) {
    output.textContent = `Profil '${profileName}' (${provider}) maskiert vorbereitet: Password=***`;
    return;
  }

  const response = await fetch(`${getApiBase()}/api/erp-profiles`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      profileName,
      provider,
      hostOrFilePath,
      port: 5432,
      databaseName: "aeins",
      username: "svc_erp",
      password,
      useTls: true
    })
  });
  output.textContent = JSON.stringify(await response.json(), null, 2);
}

function initEventBindings() {
  document.getElementById("checkHealthBtn").addEventListener("click", checkBackendHealth);
  document.getElementById("sendChatBtn").addEventListener("click", sendChatSse);
  document.getElementById("sendA2ABtn").addEventListener("click", sendA2ATask);
  document.querySelectorAll(".chip").forEach((chip) => {
    chip.addEventListener("click", () => {
      document.getElementById("chatPromptInput").value = chip.dataset.prompt || "";
    });
  });

  document.getElementById("addStepBtn").addEventListener("click", addWorkflowStep);
  document.getElementById("runWorkflowBtn").addEventListener("click", runWorkflow);
  document.getElementById("saveWorkflowBtn").addEventListener("click", saveWorkflow);
  document.getElementById("saveCustomToolBtn").addEventListener("click", saveCustomTool);
  document.getElementById("simulateWriteReqBtn").addEventListener("click", () => {
    state.approvals.unshift({
      ApprovalId: `demo-${Date.now()}`,
      PersonaName: "Fibi (Buchhaltung)",
      ToolName: "Erp.CreateCancellationInvoice",
      Summary: "Stornorechnung für RE-2026-004 beantragt",
      Status: "Pending"
    });
    renderSecurityLists();
  });
  document.getElementById("runRedTeamBtn").addEventListener("click", runRedTeamSuite);
  document.getElementById("saveErpProfileBtn").addEventListener("click", saveErpProfile);
}

document.addEventListener("DOMContentLoaded", () => {
  initTabs();
  initEventBindings();
  renderWorkflowBuilder();
  renderCustomTools();
  renderSecurityLists();
});
