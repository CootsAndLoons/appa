from baml_client import b
from baml_client.types import Message
from fastapi import FastAPI

app = FastAPI()

class Ai():
    def __init__(self):
        self.history: list[Message] = []

    def chat(self, user_input: str) -> str:
        response = b.Chat(history=self.history, user_message=user_input)
    
    # Append both turns to history
        self.history.append(Message(role="user", content=user_input))
        self.history.append(Message(role="assistant", content=response))
    
        return response
    
agent = Ai()

# Usage
@app.get("/AiAnswer")
def aireply(input : str):
    response = agent.chat(input)
    return {"answer" : response}

