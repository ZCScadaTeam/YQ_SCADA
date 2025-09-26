namespace DiskSortMachine.APP.Views.Curves;


    class CsvReader
    {
        public static bool IsAllDigits(string input)
        {
            return !string.IsNullOrEmpty(input) && input.All(char.IsDigit);
        }
        public static void ReadFirstTwoColumns(string filePath, out List<double> list1, out List<double> list2 ,out List<double> listY)
        {
            list1 = new List<double>();
            list2 = new List<double>();
           listY = new List<double>();
           int index = 0;
            try
            {
                using (var reader = new StreamReader(filePath))
                {
                    while (!reader.EndOfStream)
                    {
                        var line = reader.ReadLine();
                        if (string.IsNullOrWhiteSpace(line)) continue;
                       
                        var values = line.Split(',');
                        if (IsAllDigits(values[0])==false)
                        {
                            continue;
                        }
                        if (values.Length >= 2)
                        {
                            index++;
                            list1.Add(Convert.ToDouble(values[0]));
                            list2.Add(Convert.ToDouble(values[1]));
                            listY.Add(index);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
               throw new Exception("读取 CSV 文件时出错：" + ex.Message);
            }
        }
    }