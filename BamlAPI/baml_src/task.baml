enum Objective {
   Chat @description(#"The user's intention is to chat"#)
   CreateEvent @description(#"The user's intention is to add a new task to his calendar."#)
}

class Result {
  objectives Objective[]
  tasks Task[]
  message string? @description(#"Chat reply if any objective is Chat"#)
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

function Chat2(history: Message[], user_message: string) -> Result{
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

test OutcomeTest{
  functions [Chat2]
  args{
    history []
    user_message "Today I have to pick up my kids from school at 3 pm. Also how are you today?" 
  }
  @@assert({{ "CreateEvent" in this.objectives }})
}

test MultipleOutcomes{
  functions [Chat2]
  args{
    history []
    user_message "Today I have to pick up my kids from school at 3 pm and I also have a doctor's appointment next week at 20:00." 
  }
  @@assert({{ this|length == 2 }})
}