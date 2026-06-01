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
    item.textContent = session.title;
    item.addEventListener("click", () => switchSession(session.id));
    container.appendChild(item);
  });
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
    const bubble = document.createElement("div");
    if (msg.role === "user") {
      bubble.className = "outgoing-chats";
      bubble.innerHTML = `
        <div class="outgoing-msg">
          <div class="outgoing-chats-msg">
            <p>${msg.content}</p>
            <span class="time">You</span>
          </div>
        </div>`;
    } else {
      bubble.className = "received-chats";
      bubble.innerHTML = `
        <div class="received-msg">
          <div class="received-msg-inbox">
            <p>${msg.content}</p>
            <span class="time">AI Assistant</span>
          </div>
        </div>`;
    }
    msgPage.appendChild(bubble);
  });

  msgPage.scrollTop = msgPage.scrollHeight;
  loadSessions();
}

function handleLogout() {
  // Call the logout endpoint
  fetch("/Identity/Account/Logout", {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
    },
  })
    .then(() => {
      // Redirect to landing page after logout
      window.location.href = "/LandingPage";
    })
    .catch((error) => {
      console.error("Logout failed:", error);
      // Redirect anyway in case of error
      window.location.href = "/LandingPage";
    });
}
