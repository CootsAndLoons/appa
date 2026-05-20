function NewChat() {
  const lastChatsOnChat = document.querySelectorAll(".outgoing-chats");
  const receivedChatsOnChat = document.querySelectorAll(".received-chats");

  console.log(lastChatsOnChat.length);

  if (lastChatsOnChat.length === 0) {
    return;
  }
  const LastChats = document.getElementById("Last-Chats");
  const newChat = document.createElement("h5");
  newChat.classList.add("Last-Chats-Title");
  newChat.textContent = "AI Title";
  LastChats.appendChild(newChat);
  lastChatsOnChat.forEach((Chats) => {
    Chats.remove();
  });
  receivedChatsOnChat.forEach((Chats) => {
    Chats.remove();
  });
}
