from baml_client.sync_client import b
from baml_client.types import Message
from fastapi import FastAPI
from pydantic import BaseModel
from datetime import date


class ClientModel(BaseModel):
    prompt: str
    history: list[Message] = []


class CleanAnswerModel(BaseModel):
    field: str
    raw_input: str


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

        parsed_Tasks = []
        for objective, tasks in task_groups:
            for task in tasks:
                questions = []
                if objective == "CreateEvent":
                    missing_fields = []
                    for k, v in vars(task).items():
                        if v is None:
                            missing_fields.append(k)
                    for field in missing_fields:
                        print(field)
                        questions.append(self.b.Clarify(field))
                parsed_Tasks.append(
                    {
                        "Objective": objective,
                        "task": task,
                        "questions": questions,
                    }
                )

        hasQuestions = any(len(item["questions"]) > 0 for item in parsed_Tasks)
        all_tasks = [item["task"] for item in parsed_Tasks]
        all_objectives = [item["Objective"] for item in parsed_Tasks]

        if chat_reply and len(all_tasks) == 0:
            message = chat_reply
        else:
            message = self.b.Respond(
                hasQuestions=hasQuestions,
                tasks=all_tasks,
                objectives=all_objectives,
                chatReply=chat_reply,
            )

        history.append(Message(role="user", content=user_message))
        history.append(Message(role="assistant", content=message))

        return {
            "ParsedTasks": parsed_Tasks,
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


@app.post("/CleanAnswer/")
async def clean_answer(request: CleanAnswerModel):
    result = b.CleanAnswer(field=request.field, raw_input=request.raw_input)
    return {"value": result}
