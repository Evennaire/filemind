import openpyxl
import xlrd
import pandas as pd
import json
from utils import *
import warnings
warnings.filterwarnings("ignore")
import sys
# sys.stdout = open('readExcel_yyw.txt', 'w', encoding='utf-8')
import pandas as pd
# 显示完整的数据输出
pd.set_option('display.max_rows', None)
pd.set_option('display.max_columns', None)
pd.set_option('display.expand_frame_repr', False)


def excel_date_to_formatted_string(excel_date):
    if excel_date < 0 or excel_date > 50000:
        return excel_date
    date_obj = xlrd.xldate.xldate_as_datetime(excel_date, datemode=0)  # datemode: 0 for 1900-based, 1 for 1904-based
    if 2023 <= date_obj.year <= 2024:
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

def get_header_rows_count(df):
    how_much = gpt4_api_1("有几行表头？直接输出数字，如2", [construct_user(str(df.head()))])
    match = re.search(r'\d+', how_much)
    if match:
        print("match.group: " + str(int(match.group())))
        return int(match.group())
    else:
        raise ValueError("No numbers found.")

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
            # 删除最后一列
            # df = df.iloc[:, :-1]
            first_number = get_header_rows_count(df)

            columns = get_combined_header(df, ws, int(first_number))
            df = df.drop(range(int(first_number))).reset_index(drop=True)
            df.columns = columns
            
            df = df.dropna(how='all')  # 去掉全是null的行
            # print(df)
            data = df.to_dict(orient='records')
            # with open(f'{sheet_name}_data.json', 'w', encoding='utf-8') as file:
            #         json.dump(data, file, ensure_ascii=False, indent=4)
            
            all_sheets_data[sheet_name] = data

        except Exception as e:  # 处理工作表时出现异常
            print(f"Error processing sheet '{sheet_name}': {e}", file=sys.stderr)
    return all_sheets_data


# input_path = '助学金\\2023年秋助学金送审材料\\2023年春季贫困学生免学费、免教材资金发放表.xlsx'
# input_path = '助学金\\2023年秋助学金送审材料\\2023年秋季学期高中阶段受助学生信息统计表    新增.xlsx'
# input_path = "助学金\\2023春\\西宁市第二十一中学2023年春季学期高中阶段国家助学金发放表.xlsx"
# input_path = "班主任津贴\\高中部班主任津贴报表2022年.xlsx"
# input_path = "学校记录通报和综合素质\\高一·1班 2023年09月综合素质得分及等第.xlsx"
# input_path = "学校记录通报和综合素质\\高中部记录统计（9.4-9.10）.xlsx"
# input_path = '8-10月来煤质量.xlsx'
# all_data = process_all_sheets(input_path)
# sys.stdout.close()