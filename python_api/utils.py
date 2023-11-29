# -*- coding: UTF-8 -*-
import openai
import re
import tiktoken
import pandas as pd
import os

def construct_system(text):
    return construct_text("system", text)

def construct_text(role, text):
    return {"role": role, "content": text}

def construct_user(text):
    return construct_text("user", text)

def gpt4_api(system, history):
    """ 返回str，参数为str,List """
    api_key = os.getenv('OPENAI_API_KEY')
    api_key = 'REMOVED_SECRET'
    openai.api_key = api_key

    try:  # gpt-4-1106-preview: Returns a maximum of 4,096 output tokens. CONTEXT WINDOW 128,000 tokens
        response = openai.ChatCompletion.create(model="gpt-4-1106-preview", messages=[construct_system(system), *history])
        return response['choices'][0]['message']['content']
    except openai.error.ServiceUnavailableError:
        print('The server is overloaded or not ready yet. Please try again later.')
        return None
    except Exception as e:
        print(f'Unexpected error occurred: {e}')
        return None
    
def turbo_api(system, history):
    """ 返回str，参数为str,List """
    api_key = os.getenv('OPENAI_API_KEY')
    api_key = 'REMOVED_SECRET'
    openai.api_key = api_key

    try:
        response = openai.ChatCompletion.create(model="gpt-3.5-turbo-16k-0613", messages=[construct_system(system), *history])
        return response['choices'][0]['message']['content']
    except openai.error.ServiceUnavailableError:
        print('The server is overloaded or not ready yet. Please try again later.')
        return None
    except Exception as e:
        print(f'Unexpected error occurred: {e}')
        return None
    
def extract_code_segment(text):
    pattern = r'new_data\s*=\s*\{.*?\}'
    match = re.search(pattern, text, re.DOTALL)  # re.DOTALL使.匹配包括换行在内的所有字符
    if match:
        return match.group()
    return None

def count_tokens(text="", model="gpt-4"):
    """计算token个数"""
    encoder = tiktoken.encoding_for_model(model)
    return len(encoder.encode(text))

def extract_bracket_content(text):
    # 使用正则表达式匹配第一个 '{' 到最后一个 '}' 之间的内容
    match = re.search(r'\{.*\}', text, re.DOTALL)
    if match:
        return match.group(0)
    else:
        return "No match found"

def convert_xls_to_xlsx(src_file_path):
    base_name = os.path.splitext(src_file_path)[0]
    dest_file_path = base_name + '.xlsx'
    xls = pd.read_excel(src_file_path, sheet_name=None)

    # 使用 Pandas 的 ExcelWriter 和 openpyxl 引擎保存为 xlsx
    with pd.ExcelWriter(dest_file_path, engine='openpyxl') as writer:
        for sheet_name, df in xls.items():
            # 遍历所有列名
            df.columns = [col if "Unnamed" not in col else '' for col in df.columns]
            # 遍历除了列名外的每个单元格
            for col in df.columns:
                df[col] = df[col].apply(lambda x: '' if isinstance(x, str) and 'Unnamed' in x else x)
            df.to_excel(writer, sheet_name=sheet_name, index=False)
    print(f"Converted '{src_file_path}' to '{dest_file_path}'")
