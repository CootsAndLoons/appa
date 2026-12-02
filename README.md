# APPA

A calendar you manage by chatting. You tell the assistant what you need, like "add a dentist appointment next Tuesday at 3", and it creates, updates, deletes or finds the events for you. When something is missing, like the time or the place, it asks a follow-up question first.

This was a group project in our second semester at Fontys ICT (spring 2026).

## Features

- Chat with an assistant to create, update, delete and look up calendar events
- Follow-up questions when an event is missing information
- Chat sessions that are saved, so you can go back to an earlier conversation
- Calendar view of all your events
- Search that combines vector search (embeddings with pgvector) and PostgreSQL full-text search, merged with reciprocal rank fusion
- Accounts with ASP.NET Core Identity

## How it works

```
Browser ──> APPA (ASP.NET Core Razor Pages)
              ├── PostgreSQL + pgvector   events, chat sessions, users
              ├── Ollama                  embeddings (nomic-embed-text) for search
              └── BamlAPI (Python, FastAPI)
                    └── LLM via BAML      understands the message and writes the reply
```

The C# app sends each chat message to `BamlAPI`. That service uses [BAML](https://docs.boundaryml.com) to work out what the user wants (chat, create, update, delete or look up events), pulls out the event details, and comes up with follow-up questions for anything that's missing. The C# side stores the events with an embedding, so later questions like "when is my dentist appointment?" can find them even when the wording is different.

| Project | What it does |
|---|---|
| `APPA` | Razor Pages frontend: chat, calendar, settings, login and register |
| `APPA.BLL` | Services: events, the question flow and the search ranking |
| `APPA.DAL` | Entity Framework Core context, migrations and repositories |
| `APPA.Domain` | Domain classes and DTOs |
| `BamlAPI` | Python service with the BAML prompts |

## BAML

The part of this project I liked most is [BAML](https://docs.boundaryml.com). Normally you'd write a prompt, ask the model to answer in JSON, and then hope the JSON parses into the shape you need. In BAML you describe the output as types and write each prompt as a function with typed inputs and outputs, in `.baml` files:

```baml
class Task {
  who string[]?
  what string?
  where string?
  start_time string?
  end_time string?
}

class Result {
  objectives Objective[]
  create_tasks Task[]
  update_tasks Task[]
  delete_tasks Task[]
  query_tasks Task[]
}

function Extract(history: Message[], user_message: string, today: string) -> Result {
  client CustomOllama
  prompt #"
    You are a smart assistant that parses a user's natural language message
    into a structured calendar intent. ...
    {{ ctx.output_format }}
  "#
}
```

BAML generates a typed Python client from these files, so `b.Extract(...)` just returns a `Result` object. Switching to a different model only means changing the `client`. Prompts can also be tested in `.baml` files: `create_tests.baml` has test cases for things like relative dates ("next week"), several events in one message and messages with missing information.

## Tech stack

- C# and .NET 10, ASP.NET Core Razor Pages, ASP.NET Core Identity
- Entity Framework Core with PostgreSQL and pgvector
- Python 3.14, FastAPI and BAML
- Ollama for embeddings

## Running it locally

Requires the .NET 10 SDK, PostgreSQL with the pgvector extension, Ollama, and Python 3.14 with [uv](https://docs.astral.sh/uv/).

1. Add a `ConnectionStrings:DefaultConnection` for your PostgreSQL database to `APPA/appsettings.Development.json`, then create the tables:
   ```bash
   dotnet ef database update --project APPA.DAL --startup-project APPA
   ```
2. Pull the embedding model:
   ```bash
   ollama pull nomic-embed-text
   ```
3. Start the BAML service on port 8000:
   ```bash
   cd BamlAPI
   uv run uvicorn APPA:app --port 8000
   ```
   The LLM client is configured in `BamlAPI/baml_src/clients.baml`.
4. Start the web app:
   ```bash
   dotnet run --project APPA
   ```

## Team

Made by Bartosz Glib, Diana Tănase, Murad Habash, Jose Garcia and Ivan Staykov.

My part: the chat page and saved chat sessions, creating, updating, deleting and looking up events through the chat, the follow-up questions with BAML, the search ranking, the register and login pages, and moving the database to Azure.
