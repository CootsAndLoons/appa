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
        response = self.b.Extract(
            history=history, user_message=user_message, today=date_today
        )

        task_groups = [
            ("CreateEvent", response.create_tasks),
            ("UpdateEvent", response.update_tasks),
            ("DeleteEvent", response.delete_tasks),
            ("QueryEvent", response.query_tasks),
        ]

        tasks_with_questions = []
        for objective, tasks in task_groups:
            for task in tasks:
                # what are the missing fields
                missing_fields = []
                for k, v in vars(task).items():
                    if v is None:
                        missing_fields.append(k)
                # write question for each field
                questions = []
                for field in missing_fields:
                    print(field)
                    questions.append(self.b.Clarify(field))
                # json
                tasks_with_questions.append(
                    {
                        "Objective": objective,
                        "task": task,
                        "questions": questions,
                    }
                )

        hasQuestions = any(len(item["questions"]) > 0 for item in tasks_with_questions)
        all_tasks = [item["task"] for item in tasks_with_questions]

        message = self.b.Respond(
            hasQuestions=hasQuestions,
            tasks=all_tasks,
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
