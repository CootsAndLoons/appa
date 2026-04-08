from baml_client import b
from baml_client.types import Message, Task
from fastapi import FastAPI

app = FastAPI()

class Ai():
    def __init__(self):
        self.history: list[Message] = []
        self.tasks:  list[Task] = []
    def chat(self, user_input: str) -> str:
        response = b.Chat2(history=self.history, user_message=user_input)
    
        self.history.append(Message(role="user", content=user_input))
        self.history.append(Message(role="assistant", content=str(response.what)))

        return response
    
agent = Ai()

# Usage
@app.get("/AiAnswer")
def aireply(input : str):
    response = agent.chat(input)
    return {"answer" : response}

