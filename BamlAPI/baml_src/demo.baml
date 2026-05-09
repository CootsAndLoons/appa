class ToolCall {
  tool string
  args map<string, string>
}

class AgentResponse {
  message string?
  tool_call ToolCall?  // null = agent is done
}

function RunAgent(history: string) -> AgentResponse {
  client CustomOllama 
  prompt #"
    You are an agent with one tool: get_weather(city: string).

    Always respond with JSON matching this shape:
    - To call a tool: {"message": null, "tool_call": {"tool": "get_weather", "args": {"city": "..."}}}
    - When done:      {"message": "your answer here", "tool_call": null}

    History: {{ history }}

    {{ ctx.output_format }}
  "#
}