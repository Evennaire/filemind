from flask import Flask, request
import os
import json
from database import store_to_db, load_from_db, clear_db
from embedding import process_embedding
from readExcel import process_all_sheets
from readWord import *

app = Flask(__name__)

app.config['UPLOAD_FOLDER'] = '.'
app.config['DEBUG'] = True

@app.route("/")
def hello_world():
    return "<p>Hello, World!</p>"


"""
input: file
output: structured file content as dict, with [sheet name] or [word file name] as key
{
    "sheet1": [
        item1,
        item2,
        ...
    ],
    "sheet2": [
        ...
    ]
}
items will be embedded and added to vector db
"""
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
        if os.path.exists(file_path):
            os.remove(file_path)

        response['payload'] = process_res
        return response
    elif file.filename.endswith(".docx"):
        file_path = os.path.join(app.config['UPLOAD_FOLDER'], file.filename)
        file.save(file_path)
        assert len(file.filename.split(".")) == 2
        excel_filename = file.filename.split(".")[0] + ".xlsx"
        output_path = os.path.join(app.config['UPLOAD_FOLDER'], excel_filename)
        process_res = process_word_generate_excel(file_path, output_path)

        process_non_table_content = get_non_table_content(file_path)
        process_json_table_content = get_table_content_to_json(file_path)
        os.remove(file_path)
        os.remove(output_path)


        # todo
        if process_json_table_content == None:
            response['payload'] = process_res
        else:
            response['payload'] = {"word": [process_json_table_content]}
        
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
    embeddings = process_embedding(json_contents, 1)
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

    embedding = process_embedding(content, 0)
    answer = load_from_db(content, embedding)

    response['payload'] = {
        "answer": answer
    }
    return response

@app.route("/clearDatabase", methods=['POST'])
def clear_database():
    response = {
        'status': 200,
        'message': "success",
        'payload': {}
    }

    clear_db()

    response['payload'] = {
    }
    return response

if __name__ == "__main__":
    app.run(host='127.0.0.1', port=5000)
