from typing import List, Dict

import json
import openai

LOG_FILE = 'api.log'

def process_embedding(text: Dict[str, Dict], mode: int, model: str ="text-embedding-ada-002") -> Dict[str, List]:
    api_key = "REMOVED_SECRET"
    openai.api_key = api_key
    # Query
    if mode == 0:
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
    # Excel or Word
    if mode == 1:
        embeddings = {}
        for sheet_name, sheet_content in text.items():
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
