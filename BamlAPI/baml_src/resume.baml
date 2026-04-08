class Message {
  role string
  content string 
}

function Chat(history: Message[], user_message: string) -> string {
  client CustomOllama 
  prompt #"
    You are a helpful and natural conversational assistant.
    Use the conversation history to understand context, remember details, and provide consistent answers.

    History:
    {% for msg in history %}
    {{ msg.role }}: {{ msg.content }}
    {% endfor %}
    user: {{ user_message }}

    Respond as the assistant. Reply with only your response, nothing else.
  "#
}


