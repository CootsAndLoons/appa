enum Objective {
  Chat @description(#"The user's intention is to chat"#)
  CreateEvent @description(#"The user's intention is to create a new task"#)
  QueryEvent @description(#"The user's intention is to search for specific event"#)
  DeleteEvent @description(#"The user's intention is to delete an event"#)
  UpdateEvent @description(#"The user's intention is to update an event"#)
  //UpdateEvent @description(#"The user's intention is to update an existing task."#)
}

class Task {
  who string[]? @description(#"People involved. Empty array if not mentioned."#)
  what string? @description(#"Description of the event"#)
  where string? @description(#"Location. Null if not mentioned."#)
  start_time string? @description(#"ISO 8601 formatted string without timezone (e.g., 2026-05-06T14:30:00)"#)
  end_time string? @description(#"ISO 8601 formatted string without timezone (e.g., 2026-05-06T15:30:00)"#)
}

class Result {
  objectives Objective[] @description(#"The user's objectives. One of: Chat, CreateEvent, QueryEvent."#)
  tasks Task[]
  message string? @description(#"Chat reply if any objective is Chat"#)
}
class Question {
  field string 
  message string  
}

class Message {
  role string
  content string 
}

function Extract(history: Message[], user_message: string, today: string) -> Result{
  client CustomOllama1 
  prompt #"
    You are a smart assistant that parses a user's natural language message
    into a structured calendar intent. Use the conversation history for context.
    Today's date is: {{today}}
    History:
    {% for msg in history %}
    {{ msg.role }}: {{ msg.content }}
    {% endfor %}

    User: {{ user_message }}

    {{ ctx.output_format }}
  "#
}

function Clarify(field: string) -> Question{
  client CustomOllama1 
  prompt #"
    The following field was missed by the user, please ask him a question to clarify. 
    {{field}}
    {{ctx.output_format}}
  "#
}

test OutcomeTest{
  functions [Extract]
  args{
    history []
    user_message "Today I have to pick up my kids from school at 3 pm. It's going to be 3 hours long. Also how are you today?" 
    today "2026-05-06"
  }
  @@assert({{ "CreateEvent" in this.objectives }})
}

test MultipleOutcomes{
  functions [Extract]
  args{
    history []
    user_message "Today I have to pick up my kids from school at 3 pm and I also have a doctor's appointment next week at 20:00." 
    today "2026-05-06"
  }
  @@assert({{ this.tasks|length == 2 }})
}