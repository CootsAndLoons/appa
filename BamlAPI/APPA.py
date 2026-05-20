from baml_client.sync_client import b
from baml_client.types import Message
from fastapi import FastAPI
from pydantic import BaseModel
from datetime import date


class ClientModel(BaseModel):
    prompt: str
    history: list[Message] = []


class AiService:
    def __init__(self, baml_client):
        self.b = baml_client

    def Parse(self, user_message: str, date_today: str, history: list[Message]) -> str:
        print(history)
        response = self.b.Extract(
            history=history, user_message=user_message, today=date_today
        )

        chat_reply = None
        if "Chat" in [o.value for o in response.objectives]:
            chat_reply = self.b.ChatReply(history=history, user_message=user_message)

        task_groups = [
            ("CreateEvent", response.create_tasks),
            ("UpdateEvent", response.update_tasks),
            ("DeleteEvent", response.delete_tasks),
            ("QueryEvent", response.query_tasks),
        ]

        tasks_with_questions = []
        for objective, tasks in task_groups:
            for task in tasks:
                missing_fields = []
                for k, v in vars(task).items():
                    if v is None:
                        missing_fields.append(k)
                questions = []
                for field in missing_fields:
                    print(field)
                    questions.append(self.b.Clarify(field))
                tasks_with_questions.append(
                    {
                        "Objective": objective,
                        "task": task,
                        "questions": questions,
                    }
                )

        hasQuestions = any(len(item["questions"]) > 0 for item in tasks_with_questions)
        all_tasks = [item["task"] for item in tasks_with_questions]

        if chat_reply and len(all_tasks) == 0:
            message = chat_reply
        else:
            message = self.b.Respond(
                hasQuestions=hasQuestions,
                tasks=all_tasks,
                chatReply=chat_reply,
            )

        history.append(Message(role="user", content=user_message))
        history.append(Message(role="assistant", content=message))

        return {
            "ParsedTasks": tasks_with_questions,
            "message": message,
        }


baml = AiService(b)

app = FastAPI()


# Usage
@app.post("/Parse/")
async def aicreate(client: ClientModel):
    today = date.today().isoformat()
    response = baml.Parse(client.prompt, today, client.history)
    return {"answer": response}
