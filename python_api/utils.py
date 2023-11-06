import openai
import re
import tiktoken

def construct_system(text):
    return construct_text("system", text)

def construct_text(role, text):
    return {"role": role, "content": text}

def construct_user(text):
    return construct_text("user", text)

def gpt4_api(system, history):
    """ 返回str，参数为str,List """
    # api_key = os.getenv('OPENAI_API_KEY')
    api_key = "REMOVED_SECRET"
    openai.api_key = api_key

    try:  # gpt-4-0314
        response = openai.ChatCompletion.create(model="gpt-4-0314", messages=[construct_system(system), *history])
        return response['choices'][0]['message']['content']
    except openai.error.ServiceUnavailableError:
        print('The server is overloaded or not ready yet. Please try again later.')
        return None
    except Exception as e:
        print(f'Unexpected error occurred: {e}')
        return None
    
def gpt4_api_1(system, history):
    """ 返回str，参数为str,List """
    api_key = "REMOVED_SECRET"
    openai.api_key = api_key

    try:
        response = openai.ChatCompletion.create(model="gpt-4", messages=[construct_system(system), *history])
        return response['choices'][0]['message']['content']
    except openai.error.ServiceUnavailableError:
        print('The server is overloaded or not ready yet. Please try again later.')
        return None
    except Exception as e:
        print(f'Unexpected error occurred: {e}')
        return None
    
def gpt4_api_2(system, history):
    """ 返回str，参数为str,List """
    api_key = "REMOVED_SECRET"
    openai.api_key = api_key

    try:
        response = openai.ChatCompletion.create(model="gpt-4-0613", messages=[construct_system(system), *history])
        return response['choices'][0]['message']['content']
    except openai.error.ServiceUnavailableError:
        print('The server is overloaded or not ready yet. Please try again later.')
        return None
    except Exception as e:
        print(f'Unexpected error occurred: {e}')
        return None
    
def gpt4_api_3(system, history):
    """ 返回str，参数为str,List """
    api_key = "REMOVED_SECRET"
    openai.api_key = api_key

    try:
        response = openai.ChatCompletion.create(model="gpt-4-0613", messages=[construct_system(system), *history])
        return response['choices'][0]['message']['content']
    except openai.error.ServiceUnavailableError:
        print('The server is overloaded or not ready yet. Please try again later.')
        return None
    except Exception as e:
        print(f'Unexpected error occurred: {e}')
        return None
    
def turbo_api(system, history):
    """ 返回str，参数为str,List """
    # api_key = os.getenv('OPENAI_API_KEY')
    api_key = "REMOVED_SECRET"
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