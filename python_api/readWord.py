from docx import Document
import json
import os
from utils import *
from readExcel import *
import pandas as pd
# 显示完整的数据输出
pd.set_option('display.max_rows', None)
pd.set_option('display.max_columns', None)
pd.set_option('display.expand_frame_repr', False)

def read_word_document(input_path):
    """读取Word文档并提取段落文本和表格数据"""
    doc = Document(input_path)
    document_ordered_content = []
    table_count = 0

    for element in doc.element.body:
        if element.tag.endswith('p'):
            para = [p for p in doc.paragraphs if p._element == element][0]
            if para.text.strip() != "":
                document_ordered_content.append(para.text.strip())
        elif element.tag.endswith('tbl'):
            table = [t for t in doc.tables if t._element == element][0]
            table_content = []
            for row in table.rows:
                row_data = []
                for cell in row.cells:
                    row_data.append(cell.text.strip())
                if any(row_data):
                    table_content.append(row_data)
            if table_content:
                document_ordered_content.append(pd.DataFrame(table_content))
                table_count += 1
    
    return document_ordered_content

def print_non_table_content(document_ordered_content):
    """打印非表格内容的字符串"""
    non_table_contents = ""
    non_table_content = [content for content in document_ordered_content if isinstance(content, str)]
    for content in non_table_content:
        non_table_contents += content + "\n"
    return non_table_contents

def print_table_content(document_ordered_content):
    """打印表格内容的字符串"""
    table_contents = ""
    table_content = [content for content in document_ordered_content if not isinstance(content, str)]
    for content in table_content:
        table_contents += content + "\n"
    return table_contents

def write_tables_to_excel(document_ordered_content, output_path):
    """将提取的表格数据写入Excel文件"""
    with pd.ExcelWriter(output_path, engine='openpyxl') as writer:
        for index, content in enumerate(document_ordered_content):
            if isinstance(content, pd.DataFrame) and not content.empty:
                content.to_excel(writer, sheet_name=f"Table{index+1}", index=False, header=False)

def process_word_generate_excel(input_path, output_path):
    document_ordered_content = read_word_document(input_path)
    write_tables_to_excel(document_ordered_content, output_path)
    all_sheets_data = {}
    try:
        all_sheets_data = process_all_sheets(output_path)
    except Exception as e:
        print(f"Error processing file:'{input_path}': {e}", file=sys.stderr)
        
    return all_sheets_data

def get_non_table_content(input_path):
    document_ordered_content = read_word_document(input_path)
    non_table_content = print_non_table_content(document_ordered_content)
    return non_table_content

def get_table_content_to_json(input_path):
    document_ordered_content = read_word_document(input_path)
    table_content = print_table_content(document_ordered_content)
    table_content_structured = gpt4_api_1("把这段文字转成结构化的 JSON 数据（key: value的格式，例如“姓名:xx”），只需要输出转换后的 JSON，不要遗漏任何数据", [construct_user(str(table_content))])
    try:
        table_content_structured = json.loads(table_content_structured)
        return table_content_structured
    except:
        return None