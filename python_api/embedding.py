from typing import List, Union, Optional

import openai

LOG_FILE = 'api.log'

def process_embedding(text: Union[str, List[str]], model: str ="text-embedding-ada-002") -> Optional[List[List[float]]]:
    api_key = "REMOVED_SECRET"
    openai.api_key = api_key
    try:
        response = openai.Embedding.create(
            model=model,
            input=text
        )
        if response and 'data' in response and len(response['data']):
            vectors = [item['embedding'] for item in response['data']]
            return vectors
        else:
            raise ValueError("No data returned")
    except Exception as e:
        with open(LOG_FILE, 'a') as f:
            print(f"Error: {e}", file=f)
        return None
