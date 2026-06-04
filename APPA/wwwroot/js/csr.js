document
  .getElementById("msg-page")
  .addEventListener("htmx:afterSwap", function () {
    setTimeout(() => {
      this.scrollTop = this.scrollHeight;
    }, 0);

    document.addEventListener("htmx:configRequest", (e) => {
      e.detail.headers["RequestVerificationToken"] = document.querySelector(
        'input[name="__RequestVerificationToken"]',
      ).value;
    });

    var input = document.getElementById("myInput");
    input.addEventListener("keypress", function (event) {
      if (event.key === "Enter") {
        event.preventDefault();
        document.getElementById("myBtn").click();
      }
    });
  });

function onBeforeChat(form) {
  var msgPage = document.getElementById("msg-page");
  var input = document.getElementById("myInput");

  var userBubble = document.createElement("div");
  userBubble.className = "outgoing-chats";
  userBubble.innerHTML = `
        <div class="outgoing-msg">
            <div class="outgoing-chats-msg">
                <p>${input.value}</p>
                <span class="time">You</span>
            </div>
        </div>
    `;
  msgPage.appendChild(userBubble);

  document.getElementById("myBtn").disabled = true;
  input.disabled = true;
  input.style.opacity = 0.5;

  var loader = document.createElement("div");
  loader.id = "chat-loader";
  loader.className = "received-chats";
  loader.innerHTML = `
        <div class="received-msg">
            <div class="received-msg-inbox">
                <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 300 150" width="48" height="24">
                    <path fill="none" stroke="currentColor" stroke-width="15" stroke-linecap="round"
                        stroke-dasharray="300 385" stroke-dashoffset="0"
                        d="M275 75c0 31-27 50-50 50-58 0-92-100-150-100-28 0-50 22-50 50s23 50 50 50c58 0 92-100 150-100 24 0 50 19 50 50Z">
                        <animate attributeName="stroke-dashoffset" calcMode="spline"
                            dur="2" values="685;-685" keySplines="0 0 1 1" repeatCount="indefinite"/>
                    </path>
                </svg>
                <span class="time">AI Assistant</span>
            </div>
        </div>
    `;
  msgPage.appendChild(loader);
}

async function confirmDelete(eventId) {
  const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
  const sessionId = document.getElementById("sessionId")?.value;
  const body = `DeleteEventId=${eventId}` + (sessionId ? `&SessionId=${sessionId}` : "");

  const response = await fetch("/ChatPage?handler=ConfirmDelete", {
    method: "POST",
    headers: {
      "Content-Type": "application/x-www-form-urlencoded",
      "RequestVerificationToken": token
    },
    body: body
  });

  if (response.ok) {
    const html = await response.text();
    const card = document.querySelector(".delete-confirm-card");
    if (card) {
      card.insertAdjacentHTML("afterend", html);
      card.remove();
    }
  }
}

function cancelDelete(btn) {
  const card = btn.closest(".delete-confirm-card");
  if (card) {
    const bubble = document.createElement("div");
    bubble.className = "received-chats";
    bubble.innerHTML = `
      <div class="received-msg">
        <div class="received-msg-inbox">
          <p>Deletion cancelled.</p>
          <span class="time">AI Assistant</span>
        </div>
      </div>`;
    card.insertAdjacentElement("afterend", bubble);
    card.remove();
  }
}

function onAfterChat(event) {
  document.getElementById("myBtn").disabled = false;
  document.getElementById("myInput").disabled = false;
  document.getElementById("myInput").style.opacity = 1;
  const loader = document.getElementById("chat-loader");
  if (loader) loader.remove();

  var sessionId = event.detail.xhr.getResponseHeader("X-Session-Id");
  if (sessionId) {
    document.getElementById("sessionId").value = sessionId;
    loadSessions();
  }

  document.getElementById("myInput").value = "";
}
