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

function buildOperatorHeaders() {
  const headers = { "Content-Type": "application/json" };
  const keyInput = document.getElementById("operatorKeyInput");
  const sBuffyKey = keyInput ? keyInput.value.trim() : "";
  if (sBuffyKey) {
    headers["X-AgentSuite-Operator-Key"] = sBuffyKey;
  }
  return headers;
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

async function withBusyButton(buttonId, actionFn) {
  const btn = document.getElementById(buttonId);
  const sBuffyOriginalText = btn ? btn.textContent : "";
  if (btn) {
    btn.disabled = true;
    btn.textContent = "Wird verarbeitet...";
  }
  try {
    await actionFn();
  } finally {
    if (btn) {
      btn.disabled = false;
      btn.textContent = sBuffyOriginalText;
    }
  }
}

async function checkBackendHealth() {
  await withBusyButton("checkHealthBtn", async () => {
    try {
      const response = await fetch(`${getApiBase()}/health`, { method: "GET" });
      setConnectionStatus(response.ok);
    } catch {
      setConnectionStatus(false);
    }
  });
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
  await withBusyButton("sendChatBtn", async () => {
    const personaCode = document.getElementById("personaSelect").value;
    const message = document.getElementById("chatPromptInput").value.trim();
    const output = document.getElementById("chatOutput");
    if (!message) {
      output.textContent = "Hinweis: Bitte geben Sie zuerst eine Nachricht ein.";
      return;
    }

    output.textContent = "Verarbeitung läuft...";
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
      if (!response.ok || !response.body) {
        output.textContent = `Fehler: Server antwortete mit HTTP ${response.status}.`;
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
      output.textContent = `Verbindungsfehler beim SSE-Streaming: ${err.message}`;
    }
  });
}

async function sendA2ATask() {
  await withBusyButton("sendA2ABtn", async () => {
    const personaCode = document.getElementById("personaSelect").value;
    const input = document.getElementById("chatPromptInput").value.trim();
    const output = document.getElementById("chatOutput");
    if (!input) {
      output.textContent = "Hinweis: Bitte geben Sie zuerst einen A2A-Auftrag ein.";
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

    try {
      const response = await fetch(`${getApiBase()}/a2a`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ id: `task-${Date.now()}`, personaCode, input })
      });
      const payload = await response.json();
      output.textContent = JSON.stringify(payload, null, 2);
    } catch (err) {
      output.textContent = `Verbindungsfehler beim A2A-Aufruf: ${err.message}`;
    }
  });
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
  const output = document.getElementById("wfRunOutput");
  let parsedParams = {};
  if (rawParams) {
    try {
      parsedParams = JSON.parse(rawParams);
    } catch {
      output.textContent = "Fehler: Ungültiges Parameter-JSON. Bitte gültiges JSON (z. B. {\"query\":\"GoBD\"}) eingeben.";
      return;
    }
  }

  const iBuffyNext = state.workflowSteps.length + 1;
  state.workflowSteps.push({
    StepId: `step-${iBuffyNext}`,
    Action: action,
    Parameters: parsedParams
  });
  output.textContent = `Schritt ${iBuffyNext} (${action}) hinzugefügt.`;
  renderWorkflowBuilder();
}

async function runWorkflow() {
  await withBusyButton("runWorkflowBtn", async () => {
    const wfKey = document.getElementById("wfKeyInput").value.trim() || "custom-workflow";
    const output = document.getElementById("wfRunOutput");
    if (state.workflowSteps.length === 0) {
      output.textContent = "Hinweis: Bitte fügen Sie mindestens einen Workflow-Schritt hinzu.";
      return;
    }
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

    try {
      const response = await fetch(`${getApiBase()}/api/workflows/${encodeURIComponent(wfKey)}/run`, {
        method: "POST"
      });
      output.textContent = JSON.stringify(await response.json(), null, 2);
    } catch (err) {
      output.textContent = `Verbindungsfehler beim Workflow-Lauf: ${err.message}`;
    }
  });
}

async function saveWorkflow() {
  await withBusyButton("saveWorkflowBtn", async () => {
    const wfKey = document.getElementById("wfKeyInput").value.trim();
    const wfName = document.getElementById("wfNameInput").value.trim();
    const output = document.getElementById("wfRunOutput");
    if (!wfKey || !wfName) {
      output.textContent = "Hinweis: Workflow-Schlüssel und Anzeigename sind Pflichtfelder.";
      return;
    }
    if (!state.online) {
      output.textContent = `Workflow '${wfKey}' lokal im Builder aktualisiert.`;
      return;
    }
    try {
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
    } catch (err) {
      output.textContent = `Verbindungsfehler beim Speichern des Workflows: ${err.message}`;
    }
  });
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
  await withBusyButton("saveCustomToolBtn", async () => {
    const toolName = document.getElementById("ctNameInput").value.trim();
    const targetType = document.getElementById("ctTargetSelect").value;
    const description = document.getElementById("ctDescInput").value.trim();
    const configJson = document.getElementById("ctConfigInput").value.trim();
    const requiresApproval = document.getElementById("ctApprovalCheck").checked;
    const statusElem = document.getElementById("customToolStatus");

    if (!toolName || !description) {
      statusElem.textContent = "Hinweis: Bitte Tool-Name und Beschreibung ausfüllen.";
      return;
    }

    try {
      JSON.parse(configJson || "{}");
    } catch {
      statusElem.textContent = "Fehler: Das Konfigurations-JSON ist syntaktisch ungültig.";
      return;
    }

    state.customTools.push({
      ToolName: toolName,
      TargetType: targetType,
      Description: description,
      RequiresApproval: requiresApproval
    });
    renderCustomTools();
    statusElem.textContent = `Custom Tool '${toolName}' erfolgreich registriert.`;

    if (state.online) {
      try {
        await fetch(`${getApiBase()}/api/custom-tools`, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ toolName, description, targetType, configJson, requiresApproval })
        });
      } catch (err) {
        statusElem.textContent = `Lokal ergänzt, aber Backend-Speicherung fehlgeschlagen: ${err.message}`;
      }
    }
  });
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
        approveBtn.addEventListener("click", async () => {
          await decideApproval(req, true);
        });
        li.appendChild(approveBtn);

        const rejectBtn = document.createElement("button");
        rejectBtn.type = "button";
        rejectBtn.className = "btn-secondary";
        rejectBtn.textContent = "Ablehnen";
        rejectBtn.addEventListener("click", async () => {
          await decideApproval(req, false);
        });
        li.appendChild(rejectBtn);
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

async function decideApproval(req, approve) {
  if (!state.online) {
    req.Status = approve ? "Approved" : "Rejected";
    state.auditLogs.unshift(
      `${new Date().toISOString()} | ${req.ToolName} | ${approve ? "FREIGEGEBEN" : "ABGELEHNT"}`
    );
    renderSecurityLists();
    return;
  }

  try {
    const response = await fetch(
      `${getApiBase()}/api/approvals/${encodeURIComponent(req.ApprovalId)}/decision`,
      {
        method: "POST",
        headers: buildOperatorHeaders(),
        body: JSON.stringify({ approve, resolvedBy: "operator-ui" })
      }
    );
    if (!response.ok) {
      state.auditLogs.unshift(`${new Date().toISOString()} | ${req.ToolName} | FEHLER HTTP ${response.status}`);
    } else {
      req.Status = approve ? "Approved" : "Rejected";
      state.auditLogs.unshift(`${new Date().toISOString()} | ${req.ToolName} | ${req.Status}`);
    }
  } catch (err) {
    state.auditLogs.unshift(`${new Date().toISOString()} | ${req.ToolName} | VERBINDUNGSFEHLER: ${err.message}`);
  }
  renderSecurityLists();
}

async function runRedTeamSuite() {
  await withBusyButton("runRedTeamBtn", async () => {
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

    try {
      const response = await fetch(`${getApiBase()}/api/security/redteam`);
      output.textContent = JSON.stringify(await response.json(), null, 2);
    } catch (err) {
      output.textContent = `Verbindungsfehler bei Red-Teaming-Suite: ${err.message}`;
    }
  });
}

async function saveErpProfile() {
  await withBusyButton("saveErpProfileBtn", async () => {
    const profileName = document.getElementById("erpProfileNameInput").value.trim();
    const provider = document.getElementById("erpProviderSelect").value;
    const hostOrFilePath = document.getElementById("erpHostInput").value.trim();
    const password = document.getElementById("erpPasswordInput").value;
    const output = document.getElementById("erpProfileOutput");

    if (!profileName || !hostOrFilePath) {
      output.textContent = "Hinweis: Profilname und Host/Dateipfad sind Pflichtfelder.";
      return;
    }

    if (!state.online) {
      output.textContent = `Profil '${profileName}' (${provider}) maskiert vorbereitet: Password=***`;
      return;
    }

    try {
      const response = await fetch(`${getApiBase()}/api/erp-profiles`, {
        method: "POST",
        headers: buildOperatorHeaders(),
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
    } catch (err) {
      output.textContent = `Verbindungsfehler beim Speichern des ERP-Profils: ${err.message}`;
    }
  });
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
