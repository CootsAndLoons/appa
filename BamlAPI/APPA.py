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

        tasks_with_questions = []

        for task in response.create_tasks:
            missing_fields = []
            question_list = []
            for key, value in vars(task).items():
                if value is None:
                    missing_fields.append(key)

            if len(missing_fields) > 0:
                for missing_field in missing_fields:
                    question_list.append(self.b.Clarify(missing_field))
                tasks_with_questions.append({"task": task, "questions": question_list})

        # iterate over the other lists with different logic, discuss with group

        hasQuestions = any(len(item["questions"]) > 0 for item in tasks_with_questions)
        all_tasks = (
            response.create_tasks
            + response.update_tasks
            + response.delete_tasks
            + response.query_tasks
        )

        message = self.b.Respond(
            hasQuestions=hasQuestions,
            tasks=all_tasks,
        )

        history.append(Message(role="user", content=user_message))
        history.append(Message(role="assistant", content=message))

        return {
            "Objectives": response.objectives,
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
