enum Objective {
  Chat @description(#"The user's intention is to chat"#)
  CreateEvent @description(#"The user's intention is to create a new task"#)
  QueryEvent @description(#"The user's intention is to search for specific event"#)
  DeleteEvent @description(#"The user's intention is to delete an event"#)
  UpdateEvent @description(#"The user's intention is to update an event"#)
}

class Task {
  who string[]? @description(#"People involved. Empty array if not mentioned."#)
  what string? @description(#"Description of the event"#)
  where string? @description(#"Location. Null if not mentioned."#)
  start_time string? @description(#"ISO 8601 formatted string without timezone (e.g., 2026-05-06T14:30:00)"#)
  end_time string? @description(#"ISO 8601 formatted string without timezone (e.g., 2026-05-06T15:30:00)"#)
}

class Result {
  objectives Objective[]
  create_tasks Task[] @description(#"Tasks the user wants to create"#)
  update_tasks Task[] @description(#"Tasks the user wants to update"#)
  delete_tasks Task[] @description(#"Tasks the user wants to delete"#)
  query_tasks Task[] @description(#"Tasks the user wants to list"#)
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
  client CustomOllama 
  prompt #"
    You are a smart assistant that parses a user's natural language message
    into a structured calendar intent. Use the conversation history for context.
    Today's date is: {{today}}

    Classify each event into the correct list:
    - create_tasks: new events the user wants to add
    - update_tasks: existing events the user wants to modify
    - delete_tasks: existing events the user wants to remove
    - query_tasks: existing events the user wawnts to list

    History:
    {% for msg in history %}
    {{ msg.role }}: {{ msg.content }}
    {% endfor %}

    User: {{ user_message }}

    {{ ctx.output_format }}
  "#
}

function Clarify(field: string) -> Question{
  client CustomOllama 
  prompt #"
    The following field was missed by the user, please ask him a question to clarify. 
    {{field}}
    {{ctx.output_format}}
  "#
}

function ChatReply(history: Message[], user_message: string) -> string {
  client CustomOllama
  prompt #"
    You are a friendly calendar assistant. The user said something conversational
    that is not about creating, updating, deleting, or querying events.
    Respond naturally and briefly.

    History:
    {% for msg in history %}
    {{ msg.role }}: {{ msg.content }}
    {% endfor %}

    User: {{ user_message }}

    Return only the message string, no explanation.

    {{ ctx.output_format }}
  "#
}

function CleanAnswer(field: string, raw_input: string) -> string {
  client CustomOllama
  prompt #"
    The user was asked to provide a value for the field "{{ field }}" in a calendar event.
    They replied conversationally. Extract ONLY the actual value — no filler words, no conversational text.

    Examples:
    - field: "where", input: "Oh, it's in Eindhoven" → "Eindhoven"
    - field: "where", input: "at McDonald's I think" → "McDonald's"
    - field: "who", input: "It'll be me and Ivan and Sarah" → "Ivan, Sarah"
    - field: "who", input: "with my friend John" → "John"
    - field: "what", input: "Oh it's a dentist appointment" → "dentist appointment"

    field: {{ field }}
    input: {{ raw_input }}

    Return ONLY the extracted value, nothing else.

    {{ ctx.output_format }}
  "#
}

function Respond(hasQuestions: bool, tasks: Task[], objectives: string[], chatReply: string?) -> string {
  client CustomOllama
  prompt #"
    You are a friendly calendar assistant. Write a short, natural response to the user.

    {% if tasks | length > 0 %}
    The user's intents:
    {% for task in tasks %}
    - [{{ objectives[loop.index0] }}] {{ task.what }} at {{ task.start_time }}
    {% endfor %}

    {% if hasQuestions %}
    Some details are missing. Let the user know you understood their intent but need a few more details before creating the event. Keep it brief and warm.
    {% else %}
    For each intent, respond appropriately:
    - CreateEvent: Confirm the event has been scheduled. Mention the relevant details naturally.
    - QueryEvent: Acknowledge you are searching for the requested events.
    - UpdateEvent: Confirm the event has been updated.
    - DeleteEvent: Confirm the event has been deleted.
    {% endif %}
    {% endif %}

    {% if chatReply %}
    Also include this conversational reply naturally: {{ chatReply }}
    {% endif %}

    Return only the message string, no explanation.

    {{ ctx.output_format }}
  "#
}