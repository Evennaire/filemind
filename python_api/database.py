import hashlib
import openai
import pinecone

from utils import *

LOG_FILE = 'api.log'

def hash(content) -> str:
    hash_obj = hashlib.md5()
    hash_obj.update(content.encode("utf-8"))
    return hash_obj.hexdigest()

def init_db() -> pinecone.index.Index:
    openai.api_key = "REMOVED_SECRET"
    pinecone.init(api_key="REMOVED_SECRET", environment="gcp-starter")
    index = pinecone.Index("filecopilot")
    return index

def store_to_db(contents, embeddings) -> int:
	# 构造 Pinecone index 数据格式
	index = init_db()
	inputs = []
	for i in range(len(contents)):
		content = contents[i]
		embedding = embeddings[i]
		inputs.append({
			"id": hash(content),
			"values": embedding,
			"metadata": {"data": content}
		})

	# 将 embedding 存入 Pinecone index
	try:
		response = index.upsert(inputs)
		print(response["upserted_count"])
		return response["upserted_count"]
	except Exception as e:
		with open(LOG_FILE, 'a') as f:
			print(f"Error: {e}", file=f)
	return 0

def load_from_db(content, embedding) -> str:
	"""
	查询返回的数据格式如下:
	{
		'matches': [
			{
				'id': '82568d95b4bbe32662719c2dbdd8e698',
				'metadata': {
					'data': 'ORIGINAL_DATA'
				},
				'score': 0.999999881,
				'values': []
			},
			{
				'id': '82568d95b4bbe32662719c2dbdd8e698',
				'metadata': {
					'data': 'ORIGINAL_DATA'
				},
				'score': 1.00000024,
				'values': []
			}
		],
		'namespace': ''
	}
	"""
	# 查询 Pinecone index
	index = init_db()
	results = index.query(
		top_k=5, 
		vector=embedding,
		include_metadata=True
	)
	contexts = [item['metadata']['data'] for item in results['matches']]
	
 	# 构造 Prompt 并调用 GPT-4 API
	prompt = "\n\n" + "\n\n---\n\n".join(contexts) + "\n\n-----\n\n"
	print(prompt)
	answer = gpt4_api_1(content, [construct_user(prompt)])
	return answer


def clear_db() -> str:
	index = init_db()
	delete_response = index.delete(deleteAll=True, nameSpace="filecopilot")
	return delete_response