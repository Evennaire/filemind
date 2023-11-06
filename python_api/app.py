from flask import Flask, request
import os
from readExcel import process_all_sheets

app = Flask(__name__)

app.config['UPLOAD_FOLDER'] = '.'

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
