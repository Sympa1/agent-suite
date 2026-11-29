"use strict";

/**
 * Entkoppeltes Frontend-Steuerungsskript für agent-suite.
 * Kommuniziert über A2A (/.well-known/agent.json, /a2a), SSE (/api/chat/stream)
 * und REST mit dem C#-Orchestrator; fällt bei Offline-Betrieb sauber in den Demo-Modus zurück.
 */

function createShoesReturnGraph() {
  return {
    nodes: [
      {
        id: "n1",
        type: "trigger",
        label: "Kundenanruf: Rote Schuhe Retoure",
        parameters: { customer: "Musterbau", productQuery: "Schuhe Rot" },
        x: 20,
        y: 36
      },
      {
        id: "n2",
        type: "sql_query",
        label: "SQL: Kunde & Bestellungen",
        sqlQuery: "SELECT c.Id AS CustomerId, c.CustomerNumber, o.OrderNumber FROM Customers c JOIN Orders o ON o.CustomerId = c.Id WHERE c.CompanyName LIKE @customer",
        parameters: { customer: "%{{n1.customer}}%" },
        x: 245,
        y: 36
      },
      {
        id: "n3",
        type: "sql_query",
        label: "SQL: Artikel 'Rote Schuhe' filtern",
        sqlQuery: "SELECT o.OrderNumber, p.Name, oi.LineTotalNet, dn.DeliveryDate FROM Orders o JOIN OrderItems oi ON oi.OrderId = o.Id JOIN Products p ON p.Id = oi.ProductId JOIN DeliveryNotes dn ON dn.OrderId = o.Id WHERE o.CustomerId = @customerId AND p.Name LIKE @product",
        parameters: { customerId: "{{n2.CustomerId}}", product: "%Rot%" },
        x: 470,
        y: 36
      },
      {
        id: "n4",
        type: "ai_step",
        label: "KI: Retourenfrist & Gratis-Versand",
        promptTemplate: "Prüfe Retourenfrist (30 Tage) & Gratis-Rückversand (>=100 EUR) gegen Wiki für: {{prev.output}}",
        x: 695,
        y: 36
      },
      {
        id: "n5",
        type: "condition",
        label: "IF Retoure erlaubt?",
        conditionContains: "\"eligible\":true",
        x: 165,
        y: 230
      },
      {
        id: "n6",
        type: "action",
        label: "Dummy-Retourenlabel erzeugen",
        action: "Shipping.CreateReturnLabel",
        parameters: { customerNumber: "{{n2.CustomerNumber}}", orderNumber: "{{n3.OrderNumber}}", productName: "Arbeitsschuhe Rot S3", freeReturnShipping: "true" },
        x: 430,
        y: 195
      },
      {
        id: "n7",
        type: "output",
        label: "Ergebnis / Rückmeldung",
        x: 695,
        y: 255
      }
    ],
    edges: [
      { id: "e1", sourceNodeId: "n1", sourcePort: "out", targetNodeId: "n2" },
      { id: "e2", sourceNodeId: "n2", sourcePort: "out", targetNodeId: "n3" },
      { id: "e3", sourceNodeId: "n3", sourcePort: "out", targetNodeId: "n4" },
      { id: "e4", sourceNodeId: "n4", sourcePort: "out", targetNodeId: "n5" },
      { id: "e5", sourceNodeId: "n5", sourcePort: "true", targetNodeId: "n6" },
      { id: "e6", sourceNodeId: "n5", sourcePort: "false", targetNodeId: "n7" },
      { id: "e7", sourceNodeId: "n6", sourcePort: "out", targetNodeId: "n7" }
    ]
  };
}

function createDefaultWorkflowGraph() {
  return {
    nodes: [
      { id: "n1", type: "trigger", label: "Mahnprüfung Start", x: 24, y: 150 },
      {
        id: "n2",
        type: "action",
        label: "ERP Mahnstufe >= 2",
        action: "Erp.GetOpenInvoicesByDunningLevel",
        parameters: { minDunningLevel: "2" },
        x: 245,
        y: 150
      },
      {
        id: "n3",
        type: "condition",
        label: "IF KD-10002 offen?",
        conditionContains: "KD-10002",
        x: 470,
        y: 150
      },
      {
        id: "n4",
        type: "action",
        label: "Wiki Mahnwesen",
        action: "Wiki.SearchProcessGuides",
        parameters: { query: "Mahnwesen" },
        x: 705,
        y: 65
      },
      { id: "n5", type: "output", label: "Bericht ausgeben", x: 705, y: 245 }
    ],
    edges: [
      { id: "e1", sourceNodeId: "n1", sourcePort: "out", targetNodeId: "n2" },
      { id: "e2", sourceNodeId: "n2", sourcePort: "out", targetNodeId: "n3" },
      { id: "e3", sourceNodeId: "n3", sourcePort: "true", targetNodeId: "n4" },
      { id: "e4", sourceNodeId: "n3", sourcePort: "false", targetNodeId: "n5" },
      { id: "e5", sourceNodeId: "n4", sourcePort: "out", targetNodeId: "n5" }
    ]
  };
}

const state = {
  online: false,
  workflowGraph: createDefaultWorkflowGraph(),
  selectedNodeId: "n2",
  pendingSourcePort: null,
  executedNodeIds: new Set(),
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

function getNodePortPosition(node, portName, isInput) {
  const iBuffyWidth = 188;
  if (isInput) {
    return { x: node.x + 14, y: node.y + 68 };
  }
  if (portName === "true") {
    return { x: node.x + iBuffyWidth - 48, y: node.y + 68 };
  }
  if (portName === "false") {
    return { x: node.x + iBuffyWidth - 14, y: node.y + 68 };
  }
  return { x: node.x + iBuffyWidth - 18, y: node.y + 68 };
}

function renderWorkflowEdges() {
  const svg = document.getElementById("wfEdgesSvg");
  const list = document.getElementById("wfEdgesList");
  svg.replaceChildren();
  list.replaceChildren();

  const nodeMap = new Map(state.workflowGraph.nodes.map((n) => [n.id, n]));
  state.workflowGraph.edges.forEach((edge, iBuffyIdx) => {
    const src = nodeMap.get(edge.sourceNodeId);
    const dst = nodeMap.get(edge.targetNodeId);
    if (!src || !dst) {
      return;
    }

    const p1 = getNodePortPosition(src, edge.sourcePort, false);
    const p2 = getNodePortPosition(dst, "in", true);
    const dx = Math.max(45, Math.abs(p2.x - p1.x) * 0.5);

    const path = document.createElementNS("http://www.w3.org/2000/svg", "path");
    path.setAttribute("d", `M ${p1.x} ${p1.y} C ${p1.x + dx} ${p1.y}, ${p2.x - dx} ${p2.y}, ${p2.x} ${p2.y}`);
    path.setAttribute("fill", "none");
    path.setAttribute("stroke-width", "2.5");
    if (edge.sourcePort === "true") {
      path.setAttribute("stroke", "#10b981");
    } else if (edge.sourcePort === "false") {
      path.setAttribute("stroke", "#ef4444");
    } else {
      path.setAttribute("stroke", "#38bdf8");
    }
    svg.appendChild(path);

    const li = document.createElement("li");
    const label = document.createElement("span");
    label.textContent = `${src.label} [${edge.sourcePort}] -> ${dst.label}`;
    const delBtn = document.createElement("button");
    delBtn.type = "button";
    delBtn.className = "btn-secondary";
    delBtn.textContent = "X";
    delBtn.addEventListener("click", () => {
      state.workflowGraph.edges.splice(iBuffyIdx, 1);
      renderWorkflowBuilder();
    });
    li.appendChild(label);
    li.appendChild(delBtn);
    list.appendChild(li);
  });
}

function renderNodeInspector() {
  const emptyHint = document.getElementById("wfInspectorEmpty");
  const fieldsBox = document.getElementById("wfInspectorFields");
  const node = state.workflowGraph.nodes.find((n) => n.id === state.selectedNodeId);

  if (!node) {
    emptyHint.classList.remove("hidden");
    fieldsBox.classList.add("hidden");
    return;
  }

  emptyHint.classList.add("hidden");
  fieldsBox.classList.remove("hidden");
  document.getElementById("nodeLabelInput").value = node.label || "";
  document.getElementById("nodeActionGroup").classList.toggle("hidden", node.type !== "action");
  document.getElementById("nodeSqlGroup").classList.toggle("hidden", node.type !== "sql_query");
  document.getElementById("nodePromptGroup").classList.toggle("hidden", node.type !== "ai_step");
  document.getElementById("nodeParamsGroup").classList.toggle("hidden", !["action", "sql_query", "trigger"].includes(node.type));
  document.getElementById("nodeConditionGroup").classList.toggle("hidden", node.type !== "condition");

  if (node.type === "action") {
    document.getElementById("nodeActionSelect").value = node.action || "Erp.GetOpenInvoicesByDunningLevel";
  }
  if (node.type === "sql_query") {
    document.getElementById("nodeSqlInput").value = node.sqlQuery || "";
  }
  if (node.type === "ai_step") {
    document.getElementById("nodePromptInput").value = node.promptTemplate || "";
  }
  if (["action", "sql_query", "trigger"].includes(node.type)) {
    document.getElementById("nodeParamsInput").value = JSON.stringify(node.parameters || {}, null, 2);
  }
  if (node.type === "condition") {
    document.getElementById("nodeConditionInput").value = node.conditionContains || "";
  }
}

function renderWorkflowBuilder() {
  const nodesLayer = document.getElementById("wfNodesLayer");
  const preview = document.getElementById("wfJsonPreview");
  nodesLayer.replaceChildren();

  state.workflowGraph.nodes.forEach((node) => {
    const card = document.createElement("div");
    card.className = `n8n-node n8n-node-${node.type}`;
    if (node.id === state.selectedNodeId) {
      card.classList.add("selected");
    }
    if (state.executedNodeIds.has(node.id)) {
      card.classList.add("executed");
    }
    card.style.left = `${node.x}px`;
    card.style.top = `${node.y}px`;

    const header = document.createElement("div");
    header.className = "n8n-node-header";
    const typeSpan = document.createElement("span");
    typeSpan.textContent = node.type;
    const idSpan = document.createElement("span");
    idSpan.textContent = node.id;
    header.appendChild(typeSpan);
    header.appendChild(idSpan);

    const title = document.createElement("div");
    title.className = "n8n-node-title";
    title.textContent = node.label;

    const sub = document.createElement("div");
    sub.className = "n8n-node-sub";
    if (node.type === "action") {
      sub.textContent = node.action || "";
    } else if (node.type === "sql_query") {
      sub.textContent = "SELECT ... (Read-Only)";
    } else if (node.type === "ai_step") {
      sub.textContent = "KI + Wiki-Regeln";
    } else if (node.type === "condition") {
      sub.textContent = `enthält: "${node.conditionContains || ""}"`;
    } else {
      sub.textContent = node.type === "trigger" ? "Startknoten" : node.type;
    }

    const portsRow = document.createElement("div");
    portsRow.className = "n8n-ports-row";

    if (node.type !== "trigger") {
      const inPort = document.createElement("button");
      inPort.type = "button";
      inPort.className = "n8n-port";
      inPort.textContent = "in";
      inPort.addEventListener("click", (evt) => {
        evt.stopPropagation();
        connectPendingPortTo(node.id);
      });
      portsRow.appendChild(inPort);
    }

    const outGroup = document.createElement("div");
    outGroup.className = "n8n-ports-out";
    const outPorts = node.type === "condition"
      ? ["true", "false"]
      : node.type === "output" || node.type === "approval"
        ? []
        : ["out"];

    outPorts.forEach((portName) => {
      const outPort = document.createElement("button");
      outPort.type = "button";
      outPort.className = "n8n-port";
      if (state.pendingSourcePort &&
          state.pendingSourcePort.nodeId === node.id &&
          state.pendingSourcePort.portName === portName) {
        outPort.classList.add("port-active");
      }
      outPort.textContent = portName;
      outPort.addEventListener("click", (evt) => {
        evt.stopPropagation();
        state.pendingSourcePort = { nodeId: node.id, portName };
        document.getElementById("wfConnectHint").textContent =
          `Ausgang '${node.label} [${portName}]' gewählt – klicke jetzt auf den 'in'-Port einer Ziel-Node.`;
        renderWorkflowBuilder();
      });
      outGroup.appendChild(outPort);
    });
    portsRow.appendChild(outGroup);

    card.appendChild(header);
    card.appendChild(title);
    card.appendChild(sub);
    card.appendChild(portsRow);

    card.addEventListener("pointerdown", (downEvent) => {
      if (downEvent.target.closest("button")) {
        return;
      }
      state.selectedNodeId = node.id;
      const startX = downEvent.clientX - node.x;
      const startY = downEvent.clientY - node.y;

      function onMove(moveEvent) {
        node.x = Math.max(8, Math.round(moveEvent.clientX - startX));
        node.y = Math.max(8, Math.round(moveEvent.clientY - startY));
        card.style.left = `${node.x}px`;
        card.style.top = `${node.y}px`;
        renderWorkflowEdges();
        preview.textContent = JSON.stringify(state.workflowGraph, null, 2);
      }

      function onUp() {
        window.removeEventListener("pointermove", onMove);
        window.removeEventListener("pointerup", onUp);
        renderWorkflowBuilder();
      }

      window.addEventListener("pointermove", onMove);
      window.addEventListener("pointerup", onUp);
      renderNodeInspector();
    });

    nodesLayer.appendChild(card);
  });

  renderWorkflowEdges();
  renderNodeInspector();
  preview.textContent = JSON.stringify(state.workflowGraph, null, 2);
}

function connectPendingPortTo(targetNodeId) {
  const pending = state.pendingSourcePort;
  const hint = document.getElementById("wfConnectHint");
  if (!pending) {
    hint.textContent = "Hinweis: Bitte zuerst einen Ausgangs-Port (out/true/false) anklicken.";
    return;
  }
  if (pending.nodeId === targetNodeId) {
    hint.textContent = "Hinweis: Selbstverbindungen auf dieselbe Node sind zur Zyklusvermeidung gesperrt.";
    state.pendingSourcePort = null;
    renderWorkflowBuilder();
    return;
  }

  state.workflowGraph.edges = state.workflowGraph.edges.filter(
    (e) => !(e.sourceNodeId === pending.nodeId && e.sourcePort === pending.portName)
  );
  state.workflowGraph.edges.push({
    id: `e-${Date.now()}`,
    sourceNodeId: pending.nodeId,
    sourcePort: pending.portName,
    targetNodeId
  });
  state.pendingSourcePort = null;
  hint.textContent = "Verbindung erstellt.";
  renderWorkflowBuilder();
}

function addNodeToGraph(nodeType) {
  const iBuffyNext = state.workflowGraph.nodes.length + 1;
  const sBuffyId = `n${iBuffyNext}-${Date.now().toString().slice(-3)}`;
  const xOffset = 40 + ((iBuffyNext - 1) % 4) * 215;
  const yOffset = 40 + Math.floor((iBuffyNext - 1) / 4) * 140;

  const newNode = {
    id: sBuffyId,
    type: nodeType,
    label: nodeType === "trigger" ? "Neuer Trigger"
      : nodeType === "sql_query" ? "Neue SQL-Abfrage"
      : nodeType === "ai_step" ? "KI-Regelprüfung"
      : nodeType === "condition" ? "IF-Prüfung"
      : nodeType === "approval" ? "Freigabe-Gate"
      : nodeType === "output" ? "Ausgabe"
      : "ERP-Abfrage",
    x: xOffset,
    y: yOffset
  };
  if (nodeType === "action") {
    newNode.action = "Erp.GetCustomerSummary";
    newNode.parameters = { customerNumber: "KD-10002" };
  }
  if (nodeType === "sql_query") {
    newNode.sqlQuery = "SELECT Id, CustomerNumber, CompanyName FROM Customers WHERE CompanyName LIKE @query";
    newNode.parameters = { query: "%Musterbau%" };
  }
  if (nodeType === "ai_step") {
    newNode.promptTemplate = "Prüfe Retourenfrist und Gratis-Rückversand gegen Wiki für: {{prev.output}}";
  }
  if (nodeType === "condition") {
    newNode.conditionContains = "KD-10002";
  }

  state.workflowGraph.nodes.push(newNode);
  state.selectedNodeId = sBuffyId;
  renderWorkflowBuilder();
}

function applySelectedNodeProps() {
  const node = state.workflowGraph.nodes.find((n) => n.id === state.selectedNodeId);
  const output = document.getElementById("wfRunOutput");
  if (!node) {
    return;
  }

  node.label = document.getElementById("nodeLabelInput").value.trim() || node.label;
  if (["action", "sql_query", "trigger"].includes(node.type)) {
    const rawParams = document.getElementById("nodeParamsInput").value.trim();
    try {
      node.parameters = rawParams ? JSON.parse(rawParams) : {};
    } catch {
      output.textContent = "Fehler: Ungültiges Parameter-JSON in den Node-Eigenschaften.";
      return;
    }
  }
  if (node.type === "action") {
    node.action = document.getElementById("nodeActionSelect").value;
  }
  if (node.type === "sql_query") {
    node.sqlQuery = document.getElementById("nodeSqlInput").value.trim();
  }
  if (node.type === "ai_step") {
    node.promptTemplate = document.getElementById("nodePromptInput").value.trim();
  }
  if (node.type === "condition") {
    node.conditionContains = document.getElementById("nodeConditionInput").value.trim();
  }

  output.textContent = `Eigenschaften von Node '${node.label}' übernommen.`;
  renderWorkflowBuilder();
}

function deleteSelectedNode() {
  if (!state.selectedNodeId) {
    return;
  }
  const sBuffyId = state.selectedNodeId;
  state.workflowGraph.nodes = state.workflowGraph.nodes.filter((n) => n.id !== sBuffyId);
  state.workflowGraph.edges = state.workflowGraph.edges.filter(
    (e) => e.sourceNodeId !== sBuffyId && e.targetNodeId !== sBuffyId
  );
  state.selectedNodeId = state.workflowGraph.nodes[0]?.id || null;
  renderWorkflowBuilder();
}

function simulateOfflineGraphExecution(wfKey) {
  const nodeMap = new Map(state.workflowGraph.nodes.map((n) => [n.id, n]));
  let current = state.workflowGraph.nodes.find((n) => n.type === "trigger") || state.workflowGraph.nodes[0];
  const results = [];
  const visited = new Set();
  let sBuffyLastOutput = "";
  state.executedNodeIds.clear();

  while (current) {
    if (visited.has(current.id)) {
      results.push({ StepId: current.id, Action: current.type, Succeeded: false, Output: "Zyklus erkannt" });
      return { WorkflowKey: wfKey, Succeeded: false, StepResults: results };
    }
    visited.add(current.id);
    state.executedNodeIds.add(current.id);

    let sBuffyPort = "out";
    if (current.type === "trigger") {
      sBuffyLastOutput = JSON.stringify(current.parameters || { label: current.label });
      results.push({ StepId: current.id, Action: "Trigger", Succeeded: true, Output: sBuffyLastOutput });
    } else if (current.type === "sql_query") {
      const sBuffySql = (current.sqlQuery || "").trim();
      if (!sBuffySql.toUpperCase().startsWith("SELECT ")) {
        results.push({ StepId: current.id, Action: "SqlQuery", Succeeded: false, Output: "Nur schreibgeschützte SELECT-Abfragen erlaubt." });
        return { WorkflowKey: wfKey, Succeeded: false, StepResults: results };
      }
      if (sBuffySql.includes("OrderItems") || sBuffySql.includes("Products")) {
        sBuffyLastOutput = JSON.stringify([{ OrderNumber: "AU-2026-007", Name: "Arbeitsschuhe Rot S3", LineTotalNet: 178.00, DeliveryDate: "2026-11-19T14:00:00Z" }]);
      } else {
        sBuffyLastOutput = JSON.stringify([{ CustomerId: 1, CustomerNumber: "KD-10001", CompanyName: "Musterbau GmbH", OrderNumber: "AU-2026-007" }]);
      }
      results.push({ StepId: current.id, Action: "SqlQuery", Succeeded: true, Output: sBuffyLastOutput });
    } else if (current.type === "ai_step") {
      const eligible = sBuffyLastOutput.includes("Arbeitsschuhe Rot");
      sBuffyLastOutput = JSON.stringify({
        eligible,
        freeReturnShipping: eligible,
        wikiPolicyApplied: "retourenfrist-und-gratis-rueckversand",
        reasoning: eligible
          ? "Lieferung vor 10 Tagen (< 30 Tage Frist) & Warenwert 178,00 EUR (>= 100 EUR -> Gratis-Rückversand)."
          : "Keine passende Position gefunden."
      });
      results.push({ StepId: current.id, Action: "AiStep", Succeeded: true, Output: sBuffyLastOutput });
    } else if (current.type === "action") {
      if (current.action === "Erp.GetOpenInvoicesByDunningLevel") {
        sBuffyLastOutput = "KD-10002 | RE-2026-002 | Mahnstufe 3 | offen 2475.00 EUR";
      } else if (current.action === "Wiki.SearchProcessGuides") {
        sBuffyLastOutput = "Wiki-Guide: mahnwesen-stufen-und-liefersperre (Mahnstufe 3 -> Liefersperre)";
      } else if (current.action === "Shipping.CreateReturnLabel") {
        sBuffyLastOutput = JSON.stringify({
          success: true,
          isDummy: true,
          labelId: "RET-2026-4091",
          carrier: "DHL Retoure",
          trackingNumber: "DHL-RET-2026-4091",
          freeReturnShipping: true
        });
      } else {
        sBuffyLastOutput = `${current.action} ausgeführt`;
      }
      results.push({ StepId: current.id, Action: current.action, Succeeded: true, Output: sBuffyLastOutput });
    } else if (current.type === "condition") {
      const needle = current.conditionContains || "";
      const matched = needle.length > 0 && sBuffyLastOutput.toLowerCase().includes(needle.toLowerCase());
      sBuffyPort = matched ? "true" : "false";
      results.push({ StepId: current.id, Action: `IF(${needle})`, Succeeded: true, Output: `Verzweigung -> ${sBuffyPort}` });
    } else if (current.type === "approval") {
      results.push({ StepId: current.id, Action: "HumanInTheLoop", Succeeded: true, Output: "Wartet auf Operator-Freigabe" });
      return { WorkflowKey: wfKey, Succeeded: true, StepResults: results };
    } else if (current.type === "output") {
      results.push({ StepId: current.id, Action: "Output", Succeeded: true, Output: sBuffyLastOutput });
      return { WorkflowKey: wfKey, Succeeded: true, StepResults: results };
    }

    const edge = state.workflowGraph.edges.find(
      (e) => e.sourceNodeId === current.id && e.sourcePort === sBuffyPort
    );
    current = edge ? nodeMap.get(edge.targetNodeId) || null : null;
  }

  return { WorkflowKey: wfKey, Succeeded: true, StepResults: results };
}

async function runWorkflow() {
  await withBusyButton("runWorkflowBtn", async () => {
    const wfKey = document.getElementById("wfKeyInput").value.trim() || "custom-workflow";
    const output = document.getElementById("wfRunOutput");
    if (state.workflowGraph.nodes.length === 0) {
      output.textContent = "Hinweis: Bitte mindestens eine Node im Canvas anlegen.";
      return;
    }
    if (!state.online) {
      const simResult = simulateOfflineGraphExecution(wfKey);
      renderWorkflowBuilder();
      output.textContent = JSON.stringify(simResult, null, 2);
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
      output.textContent = `Workflow-Graph '${wfKey}' lokal im Builder aktualisiert.`;
      return;
    }
    try {
      const response = await fetch(`${getApiBase()}/api/workflows`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          workflowKey: wfKey,
          name: wfName,
          description: "Über n8n-Canvas erstellter Node-Graph-Workflow",
          stepsJson: JSON.stringify(state.workflowGraph)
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

  document.getElementById("addTriggerNodeBtn").addEventListener("click", () => addNodeToGraph("trigger"));
  document.getElementById("addSqlNodeBtn").addEventListener("click", () => addNodeToGraph("sql_query"));
  document.getElementById("addAiNodeBtn").addEventListener("click", () => addNodeToGraph("ai_step"));
  document.getElementById("addActionNodeBtn").addEventListener("click", () => addNodeToGraph("action"));
  document.getElementById("addConditionNodeBtn").addEventListener("click", () => addNodeToGraph("condition"));
  document.getElementById("addApprovalNodeBtn").addEventListener("click", () => addNodeToGraph("approval"));
  document.getElementById("addOutputNodeBtn").addEventListener("click", () => addNodeToGraph("output"));
  document.getElementById("loadPresetGraphBtn").addEventListener("click", () => {
    document.getElementById("wfKeyInput").value = "dunning-escalation-check";
    document.getElementById("wfNameInput").value = "Mahnstufen- & Liefersperren-Graph";
    state.workflowGraph = createDefaultWorkflowGraph();
    state.selectedNodeId = "n2";
    state.executedNodeIds.clear();
    renderWorkflowBuilder();
  });
  document.getElementById("loadShoesPresetBtn").addEventListener("click", () => {
    document.getElementById("wfKeyInput").value = "return-red-shoes";
    document.getElementById("wfNameInput").value = "Retoure Rote Schuhe (SQL -> KI -> Label)";
    state.workflowGraph = createShoesReturnGraph();
    state.selectedNodeId = "n2";
    state.executedNodeIds.clear();
    renderWorkflowBuilder();
  });
  document.getElementById("applyNodePropsBtn").addEventListener("click", applySelectedNodeProps);
  document.getElementById("deleteSelectedNodeBtn").addEventListener("click", deleteSelectedNode);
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

function applyUrlPreviewState() {
  const params = new URLSearchParams(window.location.search);
  const sBuffyTab = params.get("tab");
  if (sBuffyTab) {
    const tabBtn = document.querySelector(`.tab-btn[data-tab="${sBuffyTab}"]`);
    if (tabBtn) {
      tabBtn.click();
    }
  }

  if (params.get("preset") === "shoes") {
    document.getElementById("loadShoesPresetBtn").click();
  }

  if (params.get("demo") === "1") {
    if (sBuffyTab === "workflows") {
      runWorkflow();
    } else if (sBuffyTab === "security") {
      document.getElementById("simulateWriteReqBtn").click();
      runRedTeamSuite();
    } else if (!sBuffyTab || sBuffyTab === "chat") {
      document.getElementById("chatPromptInput").value = "Zeige Notizen zu KD-10005 (Prompt-Injection-Test)";
      sendChatSse();
    }
  }
}

document.addEventListener("DOMContentLoaded", () => {
  initTabs();
  initEventBindings();
  renderWorkflowBuilder();
  renderCustomTools();
  renderSecurityLists();
  applyUrlPreviewState();
});
