from typing import List, Dict

import json
import openai

LOG_FILE = 'api.log'

def process_embedding(json_text: Dict[str, Dict], model: str ="text-embedding-ada-002") -> Dict[str, List]:
    api_key = "REMOVED_SECRET"
    openai.api_key = api_key
    embeddings = {}
    for sheet_name, sheet_content in json_text.items():
        contents = []
        for row_content in sheet_content:
            content = str(row_content)
            contents.append(content)
        try:
            response = openai.Embedding.create(
                model=model,
                input=contents
            )
            if response and 'data' in response and len(response['data']):
                vectors = [item['embedding'] for item in response['data']]
                assert len(vectors) == len(contents)
                embeddings[sheet_name] = list(zip(contents, vectors))
            else:
                raise ValueError("No data returned")
        except Exception as e:
            with open(LOG_FILE, 'a') as f:
                print(f"Error: {e}", file=f)
    return embeddings
