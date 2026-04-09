enum Objective {
   Chat @description(#"The user's intention is to chat"#)
   CreateEvent @description(#"The user's intention is to add a new task to his calendar."#)
   UpdateEvent @description(#"The user's intention is to update an existing task"#)
}

class Chatting {
  objective Objective
  message string @description(#"The assistant's reply to the user"#)
}

class Task {
   objective Objective @description(#"The user's objective. One of: Chat, CreateEvent, UpdateEvent."#)
   who string[]
   what string
   where string
   when string
}

function Chat2(history: Message[], user_message: string) -> Task | Chatting{
  client CustomOllama 
  prompt #"
    You are a smart assistant that parses a user's natural language message
    into a structured calendar intent. Use the conversation history for context.

    History:
    {% for msg in history %}
    {{ msg.role }}: {{ msg.content }}
    {% endfor %}

    User: {{ user_message }}

    {{ ctx.output_format }}
  "#
}