from flask import Flask, request
import os
import json
from database import store_to_db, load_from_db
from embedding import process_embedding
from readExcel import process_all_sheets

app = Flask(__name__)

app.config['UPLOAD_FOLDER'] = '.'
app.config['DEBUG'] = True

@app.route("/")
def hello_world():
    return "<p>Hello, World!</p>"


@app.route("/processFile", methods=['POST'])
def read_file():
    response = {
        'status': 200,
        'message': "success",
        'payload': {}
    }

    if 'file' not in request.files:
        response['status'] = 400
        response['message'] = "No file part"
        return response

    file = request.files['file']

    if file.filename == '':
        response['status'] = 400
        response['message'] = "No selected file"
        return response
    
    if file.filename.endswith(".xlsx"):
        file_path = os.path.join(app.config['UPLOAD_FOLDER'], file.filename)
        file.save(file_path)
        process_res = process_all_sheets(file_path)
        os.remove(file_path)

        response['payload'] = process_res
        return response
    elif file.filename.endswith(".docx"):
        file.save(os.path.join(app.config['UPLOAD_FOLDER'], file.filename))
        #response['payload'] = process_res
        return response
    else:
        response['status'] = 400
        response['message'] = "Invalid file type. Currently we only support xlsx, docx"
        return response


@app.route("/createEmbedding", methods=['POST'])
def create_embedding():
    response = {
        'status': 200,
        'message': "success",
        'payload': {}
    }

    contents = request.form.get("stringList")
    file_name = request.form.get("name")
    if not contents or not file_name:
        response['status'] = 400
        response['message'] = "No content"
        return response

    json_contents = json.loads(contents)
    embeddings = process_embedding(json_contents)
    embedding_cnt = store_to_db(file_name, embeddings)
    print("Processed embedding count: ", embedding_cnt)
    response['payload'] = {
        "count": embedding_cnt
    }
    return response


@app.route("/queryAgent", methods=['POST'])
def query_agent():
    response = {
        'status': 200,
        'message': "success",
        'payload': {}
    }

    content = request.form.get("string")
    if not content:
        response['status'] = 400
        response['message'] = "No content"
        return response

    embedding = process_embedding(content)
    answer = load_from_db(content, embedding)

    response['payload'] = {
        "answer": answer
    }
    return response

# if __name__ == "__main__":
#     app.run(host='127.0.0.1', port=5678)