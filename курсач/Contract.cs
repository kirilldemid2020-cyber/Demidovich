using System;

namespace курсач
{
    public class Contract
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public int CarId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int StartMileage { get; set; }
        public int EndMileage { get; set; }
        public decimal TotalCost { get; set; }
        public string Status { get; set; }
        public int TariffId { get; set; }        // применённый тариф (Id записи в tariffs.txt)
        public decimal Discount { get; set; }    // применённая скидка (0 или 0,05)

        public Contract() { }
        public Contract(int id, int clientId, int carId, DateTime start, DateTime end, int startMileage, int endMileage, decimal totalCost, string status)
        {
            Id = id; ClientId = clientId; CarId = carId; StartDate = start; EndDate = end;
            StartMileage = startMileage; EndMileage = endMileage; TotalCost = totalCost; Status = status;
        }

        public string ToFileString() => $"{Id};{ClientId};{CarId};{StartDate:yyyy-MM-dd HH:mm};{EndDate:yyyy-MM-dd HH:mm};{StartMileage};{EndMileage};{TotalCost:F2};{Status};{TariffId};{Discount:F2}";

        public static Contract FromFileString(string line)
        {
            var p = line.Split(';');
            var contract = new Contract(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]), DateTime.Parse(p[3]),
                                        DateTime.Parse(p[4]), int.Parse(p[5]), int.Parse(p[6]), decimal.Parse(p[7]), p[8]);
            if (p.Length > 10)   // строки старого формата не содержат тариф и скидку
            {
                contract.TariffId = int.Parse(p[9]);
                contract.Discount = decimal.Parse(p[10]);
            }
            return contract;
        }

        public override string ToString() => $"Договор №{Id} от {StartDate:dd.MM.yyyy}";
    }
}
