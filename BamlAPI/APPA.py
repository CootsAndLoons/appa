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
        self.b= baml_client

    def Create(self, user_message: str, date_today: str, history:list[Message]) -> str:
        response = self.b.Extract(history=history, user_message=user_message, today=date_today)
        
        history.append(Message(role="user", content=user_message))
        history.append(Message(role="assistant", content=response.message or ""))
        for objective in response.objectives:
            if (objective=="CreateEvent"):
                missing_fields = [] 
                for task in response.tasks:
                    for  key, value in vars(task).items():
                        if value is None:
                            missing_fields.append(key)

                question_list = []
                if len(missing_fields) > 0:
                    for missing_field in missing_fields:
                        question = self.b.Clarify(missing_field)
                        question_list.append(question)

                return {"response": response, "Questions": question_list } 
        else :
            return {"response": response}
                

    
baml = AiService(b)

app = FastAPI()

# Usage
@app.post("/Create/")
async def aicreate(client: ClientModel):
    today= date.today().isoformat()
    response = baml.Create(client.prompt, today, client.history)
    return {"answer": response}