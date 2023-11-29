# -*- coding: UTF-8 -*-
import openpyxl
import xlrd
import pandas as pd
import json
import sys
import os
from utils import *
import warnings
warnings.filterwarnings("ignore")
import pandas as pd
# 显示完整的数据输出
pd.set_option('display.max_rows', None)
pd.set_option('display.max_columns', None)
pd.set_option('display.expand_frame_repr', False)
        
def excel_date_to_formatted_string(excel_date):
    """有时日期是以公式形式记录的"""
    if excel_date < 0 or excel_date > 50000:
        return excel_date
    date_obj = xlrd.xldate.xldate_as_datetime(excel_date, datemode=0)  # datemode: 0 for 1900-based, 1 for 1904-based
    if 2019 <= date_obj.year <= 2025:
        return date_obj.strftime("%Y-%m-%d")
    return 'num'

def get_combined_header(df, ws, n):
    # 获取前n行作为表头
    headers = df.head(n).values.tolist()    
    new_header = []

    headers_transposed = list(zip(*headers))
    
    for col_idx, column_values in enumerate(headers_transposed, start=1):
        combined_header = []
        for row_idx, value in enumerate(column_values, start=1):
            if pd.isna(value):
                merged_cell = find_merged_cell(ws, row_idx, col_idx)
                if merged_cell:
                    value = merged_cell.value
            if pd.notna(value):
                combined_header.append(value)
        new_header.append('-'.join(map(str, combined_header)))
    return new_header

def find_merged_cell(ws, row, col):
    """检查一个给定的单元格是否在一个合并区域内，如果是，返回该区域的左上角单元格"""
    cell = ws.cell(row=row, column=col)
    for range_string in ws.merged_cells.ranges:
        if cell.coordinate in range_string:
            # 返回合并区域的左上角单元格
            return ws[range_string.start_cell.coordinate]
    return None

def clean_and_create_dataframe(sheet_data):
    # 删除所有值为 None 的行
    sheet_data = [row for row in sheet_data if any(cell is not None for cell in row)]
    # 转置数据以便处理列
    transposed_data = list(map(list, zip(*sheet_data)))
    # 删除所有值为 None 的列
    cleaned_data = [col for col in transposed_data if any(cell is not None for cell in col)]
    # 转置回原始方向，并创建 DataFrame
    df = pd.DataFrame(list(map(list, zip(*cleaned_data))))
    return df

def get_header_tail_number(df):
    # 提取前后10行，如果不足10行则提取所有行
    num_rows = min(len(df), 10)
    df_head_tail = str(df.head(num_rows))+"\n"+str(df.tail(num_rows))

    print(df_head_tail)
    head_tail_num = gpt4_api("写出数据表中结构化数据部分第一行和最后一行的序号，不包括表头和非结构化数据，如总计、合计行。结构化数据是指那些包含具体数据记录的行。请以二元组的形式输出，例如[2,10]，不要说理由", [construct_user(df_head_tail)])

    # 正则表达式用于匹配形如 [1, 2] 或 [1,2] 的模式
    # \s* 表示零个或多个空白字符
    pattern = r'\[(\d+)\s*,\s*(\d+)\]'
    # 在字符串中寻找第一个匹配项
    matches = re.findall(pattern, head_tail_num)
    num1, num2 = map(int, matches[0])
    return num1, num2

def find_and_merge_deepest_list(d, new_items, depth=0, max_depth_info=None):
    if isinstance(d, dict):
        for value in d.values():
            if isinstance(value, list):
                # 当前深度大于记录的最大深度时，更新最大深度和对应的列表
                if depth > max_depth_info['depth']:
                    max_depth_info['depth'] = depth
                    max_depth_info['list'] = value
            elif isinstance(value, dict):
                # 继续递归，深度增加
                find_and_merge_deepest_list(value, new_items, depth + 1, max_depth_info)

def process_all_sheets(input_path):
    wb = openpyxl.load_workbook(input_path, data_only=True)  # 防止读取公式而不是数值
    all_sheets_data = {}
    cnt = 0

    for sheet_name in wb.sheetnames:
        try:
            cnt += 1
            ws = wb[sheet_name]
            sheet_data = []

            for row in ws.iter_rows():
                row_data = []
                for cell in row:
                    cell_value = cell.value
                    if isinstance(cell_value, (int, float)):  # Check if cell value is a number
                        cell_value = excel_date_to_formatted_string(cell_value)
                        if cell_value == 'num':
                            cell_value = cell.value
                    row_data.append(cell_value)
                sheet_data.append(row_data)

            # 清洗数据并创建 DataFrame
            df = clean_and_create_dataframe(sheet_data)

            if(len(df) < 21):  # 表格少于21行就直接丢进去
                print(df)
                # head_tail_json = turbo_api(f"对该文段进行关系提取，结果以json形式输出。不得省略任何信息", [construct_user(str(df))])
                head_tail_json = gpt4_api(f"对该文段进行关系提取，结果以json形式输出。不得省略任何信息", [construct_user(str(df))])
                head_tail_json = json.loads(extract_bracket_content(head_tail_json))
                print(head_tail_json)
            else:
                first_number, last_number = get_header_tail_number(df)
                print(first_number, last_number)

                df_head_tail = str(df.head(first_number+1))+"\n"+str(df.tail(len(df)-last_number-1))
                head_tail_json = gpt4_api(f"对该文段进行关系提取，结果以json形式输出。不得省略任何信息。第{str(first_number)}行数据存在一个字典列表里", [construct_user(df_head_tail)])
                head_tail_json = json.loads(extract_bracket_content(head_tail_json))

                key_names = df.iloc[first_number - 1].values
                new_members = []
                for i in range(first_number+1, min(last_number+1, len(df))):
                    row_values = df.iloc[i].values
                    new_member = dict(zip(key_names, row_values))
                    new_members.append(new_member)
                # 初始最大深度信息
                max_depth_info = {'depth': -1, 'list': None}
                # 查找并合并最深层的列表
                find_and_merge_deepest_list(head_tail_json, new_members, 0, max_depth_info)
                # 如果找到了最深层的列表，则合并
                if max_depth_info['list'] is not None:
                    max_depth_info['list'].extend(new_members)

            with open(f'{os.path.splitext(input_path)[0]}_{sheet_name}.json', 'w', encoding='utf-8') as file:
                    json.dump(head_tail_json, file, ensure_ascii=False, indent=4)

        except Exception as e:  # 处理工作表时出现异常
            print(f"Error processing sheet '{sheet_name}': {e}", file=sys.stderr)
    return all_sheets_data


# input_path = '被试费说明-TaskMind试用实验-殷翊文-2023.9.xlsx'
# input_path = '助学金\\2023年秋助学金送审材料\\2023年春季贫困学生免学费、免教材资金发放表.xlsx'
# input_path = '助学金\\2023年秋助学金送审材料\\2023年秋季学期高中阶段受助学生信息统计表    新增.xlsx'
# input_path = "助学金\\2023春\\西宁市第二十一中学2023年春季学期高中阶段国家助学金发放表.xlsx"
# input_path = "班主任津贴\\高中部班主任津贴报表2022年.xlsx"
# input_path = "学校记录通报和综合素质\\高一·1班 2023年09月综合素质得分及等第.xlsx"
# input_path = "学校记录通报和综合素质\\高中部记录统计（9.4-9.10）.xlsx"
# input_path = '8-10月来煤质量.xlsx'
input_path = 'fujia\\发货联系单_2.xlsx'

if(os.path.splitext(input_path)[1] == '.xls'):
    convert_xls_to_xlsx(input_path)
    all_data = process_all_sheets(input_path+'x')
else:
    all_data = process_all_sheets(input_path)
