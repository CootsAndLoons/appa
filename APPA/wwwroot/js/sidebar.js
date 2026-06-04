async function NewChat() {
  const lastChatsOnChat = document.querySelectorAll(".outgoing-chats");

  if (lastChatsOnChat.length === 0) {
    return;
  }

  const token = document.querySelector(
    'input[name="__RequestVerificationToken"]',
  )?.value;
  const response = await fetch("/ChatPage?handler=NewSession", {
    method: "POST",
    headers: {
      RequestVerificationToken: token,
    },
  });

  if (!response.ok) return;

  const data = await response.json();
  document.getElementById("sessionId").value = data.sessionId;

  const msgPage = document.getElementById("msg-page");
  if (msgPage) msgPage.innerHTML = "";

  loadSessions();
}

async function loadSessions() {
  const response = await fetch("/ChatPage?handler=Sessions");
  if (!response.ok) return;

  const sessions = await response.json();
  const container = document.getElementById("Last-Chats");
  if (!container) return;

  const activeId = document.getElementById("sessionId")?.value;

  container.innerHTML = "";
  sessions.forEach((session) => {
    const item = document.createElement("div");
    item.className =
      "session-item" + (session.id === activeId ? " active" : "");

    const title = document.createElement("span");
    title.className = "session-title";
    title.textContent = session.title;
    title.addEventListener("click", () => switchSession(session.id));

    const deleteBtn = document.createElement("button");
    deleteBtn.className = "session-delete-btn";
    deleteBtn.innerHTML = "&times;";
    deleteBtn.addEventListener("click", (e) => {
      e.stopPropagation();
      deleteSession(session.id);
    });

    item.appendChild(title);
    item.appendChild(deleteBtn);
    container.appendChild(item);
  });
}

async function deleteSession(sessionId) {
  const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
  const response = await fetch(`/ChatPage?handler=DeleteSession&sessionId=${sessionId}`, {
    method: "POST",
    headers: {
      "RequestVerificationToken": token
    }
  });
  if (!response.ok) return;

  const activeId = document.getElementById("sessionId")?.value;
  if (sessionId === activeId) {
    const msgPage = document.getElementById("msg-page");
    if (msgPage) msgPage.innerHTML = "";
    document.getElementById("sessionId").value = "";
  }
  loadSessions();
}

async function switchSession(sessionId) {
  const response = await fetch(
    `/ChatPage?handler=Session&sessionId=${sessionId}`,
  );
  if (!response.ok) return;

  const data = await response.json();
  document.getElementById("sessionId").value = data.sessionId;

  const msgPage = document.getElementById("msg-page");
  if (!msgPage) return;
  msgPage.innerHTML = "";

  data.messages.forEach((msg) => {
    if (msg.role === "user") {
      const bubble = document.createElement("div");
      bubble.className = "outgoing-chats";
      bubble.innerHTML = `
        <div class="outgoing-msg">
          <div class="outgoing-chats-msg">
            <p>${msg.content}</p>
            <span class="time">You</span>
          </div>
        </div>`;
      msgPage.appendChild(bubble);
    } else {
      let parsed = null;
      try { parsed = JSON.parse(msg.content); } catch {}

      if (parsed && parsed.type === "operation_results") {
        parsed.results.forEach(r => {
          if ((r.objective === "QueryEvent" || r.objective === "UpdateEvent") && r.events && r.events.length > 0) {
            if (r.objective === "UpdateEvent") {
              const label = document.createElement("p");
              label.className = "operation-label";
              label.textContent = "Updated:";
              msgPage.appendChild(label);
            }
            const container = document.createElement("div");
            container.className = "query-results";
            r.events.forEach(e => {
              const card = document.createElement("div");
              card.className = "query-result-card";
              card.innerHTML = `<strong>${e.title || ""}</strong>`;
              if (e.where_) card.innerHTML += `<p>${e.where_}</p>`;
              if (e.startTime) card.innerHTML += `<p>${e.startTime}${e.endTime ? " - " + e.endTime : ""}</p>`;
              if (e.who && e.who.length > 0) card.innerHTML += `<p>${e.who.join(", ")}</p>`;
              container.appendChild(card);
            });
            msgPage.appendChild(container);
          } else if (r.objective === "DeleteEvent") {
            const bubble = document.createElement("div");
            bubble.className = "received-chats";
            bubble.innerHTML = `
              <div class="received-msg">
                <div class="received-msg-inbox">
                  <p>${r.message}</p>
                  <span class="time">AI Assistant</span>
                </div>
              </div>`;
            msgPage.appendChild(bubble);
          }
        });
      } else if (parsed && parsed.type === "query_results") {
        const container = document.createElement("div");
        container.className = "query-results";
        parsed.events.forEach(e => {
          const card = document.createElement("div");
          card.className = "query-result-card";
          card.innerHTML = `<strong>${e.title || ""}</strong>`;
          if (e.where_) card.innerHTML += `<p>${e.where_}</p>`;
          if (e.startTime) card.innerHTML += `<p>${e.startTime}${e.endTime ? " - " + e.endTime : ""}</p>`;
          if (e.who && e.who.length > 0) card.innerHTML += `<p>${e.who.join(", ")}</p>`;
          container.appendChild(card);
        });
        msgPage.appendChild(container);
      } else {
        const bubble = document.createElement("div");
        bubble.className = "received-chats";
        bubble.innerHTML = `
          <div class="received-msg">
            <div class="received-msg-inbox">
              <p>${msg.content}</p>
              <span class="time">AI Assistant</span>
            </div>
          </div>`;
        msgPage.appendChild(bubble);
      }
    }
  });

  msgPage.scrollTop = msgPage.scrollHeight;
  loadSessions();
}
