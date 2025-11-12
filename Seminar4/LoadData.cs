using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using System.Data.SqlClient;

namespace Seminar4
{
    internal class LoadData
    {
        private List<string[]> location = new List<string[]>();
        private List<string[]> carMake = new List<string[]>();
        private List<string[]> electricType = new List<string[]>();
        private List<string[]> carInfo = new List<string[]>();
        private List<string[]> info = new List<string[]>();
        private string connectionString = "Data Source=(LocalDB)\\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\\Database1.mdf;Integrated Security=True";
        public void loadCSVData()
        {
            string filepath = "Electric_Vehicle_Population_Data.csv";
            string[] lines = File.ReadAllLines(filepath);

            foreach (string line in lines.Skip(1))
            {
                string[] values = line.Split(',');
                string[] locationSubArr = values.Skip(1).Take(4).ToArray();
                string[] carMakeSubArr = values.Skip(5).Take(3).ToArray();
                string[] electricTypeSubArr = values.Skip(8).Take(2).ToArray();
                string[] carInfoSubArr = values.Skip(10).Take(7).ToArray();

                location.Add(locationSubArr);
                carMake.Add(carMakeSubArr);
                electricType.Add(electricTypeSubArr);
                carInfo.Add(carInfoSubArr);
                info.Add(values);

            }

            location = removeDuplicates(location);
            carMake = removeDuplicates(carMake);
            electricType = removeDuplicates(electricType);
            carInfo = removeDuplicates(carInfo);
            addToDatabase(location);
            addToCarMake(carMake);
            addToDatabase(location);
            addToCarInfo(carInfo);

        }
        private List<string[]> removeDuplicates(List<string[]> arr)
        {
            arr = (from row in arr
                   group row by string.Join(",", row) into groupedRows
                   select groupedRows.First()).ToList();
            return arr;
        }

        private string createPlaceholder(int count)
        {
            string[] values = new string[count];
            for (int i = 0; i < count; i++)
            {
                values[i] = "@v" + i;
            }
            return string.Join(",", values);
        }

        private void addToDatabase(List<string[]> arr)
        {
            string insertQuery = "INSERT INTO Location(county, city, state, postalCode) VALUES(@v1, @v2, @v3, @v4)";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                foreach (string[] row in arr)
                {
                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@v1", row[0]);
                        cmd.Parameters.AddWithValue("@v2", row[1]);
                        cmd.Parameters.AddWithValue("@v3", row[2]);
                        cmd.Parameters.AddWithValue("@v4", row[3]);
                        cmd.ExecuteNonQuery();

                    }
                }
            }
        }

        private void addToCarMake(List<string[]> arr)
        {
            string insertQuery = "INSERT INTO CarMake(modelYear, make, model) VALUES(@v1, @v2, @v3)";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                foreach (string[] row in arr)
                {
                    // Skip invalid rows
                    if (row.Length < 3) continue;

                    int modelYear = 0;
                    int.TryParse(row[0], out modelYear); // Safe parse

                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@v1", modelYear);
                        cmd.Parameters.AddWithValue("@v2", row[1] ?? ""); // make
                        cmd.Parameters.AddWithValue("@v3", row[2] ?? ""); // model
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        private void addToElectricType(List<string[]> arr)
        {
            string insertQuery = "INSERT INTO ElectricType(ElectricVehicleType, CleanAlternativeFuelVehicle) VALUES(@v1, @v2)";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                foreach (string[] row in arr)
                {
                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@v1", row[0]);
                        cmd.Parameters.AddWithValue("@v2", row[1]);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        private void addToCarInfo(List<string[]> arr)
        {
            string insertQuery = @"INSERT INTO CarInfo
        (ElectricRange, BaseMSRP, LegislativeDistrict, DOLVehicleID, VehicleLocation, ElectricUtility, [2020CensusTract])
        VALUES(@v1,@v2,@v3,@v4,@v5,@v6,@v7)";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                foreach (string[] row in arr)
                {
                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@v1", ParseInt(row[0])); // ElectricRange
                        cmd.Parameters.AddWithValue("@v2", ParseInt(row[1])); // BaseMSRP
                        cmd.Parameters.AddWithValue("@v3", ParseInt(row[2])); // LegislativeDistrict
                        cmd.Parameters.AddWithValue("@v4", ParseInt(row[3])); // DOLVehicleID
                        cmd.Parameters.AddWithValue("@v5", row[4]);           // VehicleLocation
                        cmd.Parameters.AddWithValue("@v6", row[5]);           // ElectricUtility
                        cmd.Parameters.AddWithValue("@v7", ParseInt(row[6])); // 2020CensusTract

                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        private object ParseInt(string s)
        {
            if (int.TryParse(s, out int num))
                return num;
            return DBNull.Value;
        }

        public void ExportTableToCSV(string tableName)
        {
            string exportPath = $"{tableName}_Export.csv"; // Output file in project folder
            string query = $"SELECT * FROM {tableName}";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                using (StreamWriter writer = new StreamWriter(exportPath))
                {
                    // Write header
                    string[] columnNames = Enumerable.Range(0, reader.FieldCount)
                                                     .Select(reader.GetName)
                                                     .ToArray();
                    writer.WriteLine(string.Join(",", columnNames));

                    // Write data rows
                    while (reader.Read())
                    {
                        string[] fields = new string[reader.FieldCount];
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            string val = reader[i]?.ToString()?.Replace(",", " "); // avoid CSV breaks
                            fields[i] = val;
                        }
                        writer.WriteLine(string.Join(",", fields));
                    }
                }
            }
        }





    }
}
