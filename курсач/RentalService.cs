using System;
using System.Linq;

namespace курсач
{
    // Результат расчёта стоимости аренды
    public class RentalQuote
    {
        public int Days;          // количество суток
        public Tariff Tariff;     // применённый тариф
        public decimal Discount;  // скидка (0 или 0,05)
        public decimal Cost;      // стоимость с учётом скидки
        public string Error;      // причина отказа (null, если расчёт выполнен)
        public bool IsValid => Error == null;
    }

    // Правила аренды: проверки, расчёт стоимости, оформление, изменение и завершение договора.
    // Формы только вызывают методы этого класса и показывают сообщения.
    public class RentalService
    {
        public const decimal LoyaltyDiscount = 0.05m;
        public const int MinClientAge = 21;
        public const int MinClientExperience = 2;

        private readonly DataManager _data;

        public RentalService(DataManager data) { _data = data; }

        // Количество суток: разность календарных дат, но не менее одних суток
        public static int GetDays(DateTime start, DateTime end)
        {
            int days = (int)(end.Date - start.Date).TotalDays;
            return days <= 0 ? 1 : days;
        }

        // Постоянный клиент: есть хотя бы один другой завершённый договор
        public bool IsRegularClient(int clientId, int excludeContractId = 0)
        {
            return _data.Contracts.Any(c => c.ClientId == clientId && c.Status == "Завершен" && c.Id != excludeContractId);
        }

        // Тариф договора: сохранённый в договоре, а для старых записей – по модели автомобиля
        public Tariff TariffOf(Contract contract, Car car)
        {
            return _data.GetTariffById(contract.TariffId) ?? _data.GetTariffByModel(car.Model);
        }

        public string ValidateClient(Client client)
        {
            if (client.Age < MinClientAge) return "Клиент моложе 21 года. Аренда запрещена!";
            if (client.DrivingExperience < MinClientExperience) return "Стаж вождения менее 2 лет. Аренда запрещена!";
            return null;
        }

        public string ValidatePeriod(Car car, DateTime start, DateTime end, int excludeContractId = 0)
        {
            if (end <= start) return "Дата окончания должна быть позже даты начала!";
            if (!_data.IsCarAvailable(car.Id, start, end, excludeContractId)) return "Этот автомобиль уже занят на выбранные даты!";
            return null;
        }

        public string ValidateStartMileage(Car car, int startMileage)
        {
            if (startMileage < 0 || startMileage > 1000000) return "Начальный пробег должен быть от 0 до 1 000 000 км!";
            if (startMileage != car.Mileage) return $"Начальный пробег должен совпадать с пробегом автомобиля ({car.Mileage} км)!";
            return null;
        }

        // Единый расчёт для предварительной стоимости, оформления, изменения и возврата
        public RentalQuote GetQuote(Car car, Client client, DateTime start, DateTime end, int startMileage, int endMileage,
                                    int excludeContractId = 0, decimal? fixedDiscount = null, Tariff fixedTariff = null)
        {
            var quote = new RentalQuote();
            quote.Error = ValidatePeriod(car, start, end, excludeContractId);
            if (quote.Error != null) return quote;

            quote.Tariff = fixedTariff ?? _data.GetTariffByModel(car.Model);
            if (quote.Tariff == null) { quote.Error = "Для модели автомобиля не найден тариф!"; return quote; }

            quote.Days = GetDays(start, end);
            quote.Discount = fixedDiscount ?? (client != null && IsRegularClient(client.Id, excludeContractId) ? LoyaltyDiscount : 0m);
            quote.Cost = Math.Round(_data.CalculateCost(quote.Tariff, quote.Days, startMileage, endMileage) * (1 - quote.Discount), 2);
            return quote;
        }

        public Contract CreateContract(Car car, Client client, DateTime start, DateTime end, int startMileage, out string error)
        {
            error = ValidateClient(client) ?? ValidateStartMileage(car, startMileage);
            if (error != null) return null;

            var quote = GetQuote(car, client, start, end, startMileage, startMileage);
            if (!quote.IsValid) { error = quote.Error; return null; }

            var contract = new Contract
            {
                Id = _data.GetNextContractId(),
                ClientId = client.Id,
                CarId = car.Id,
                StartDate = start,
                EndDate = end,
                StartMileage = startMileage,
                EndMileage = 0,
                TotalCost = quote.Cost,
                Status = "Активен",
                TariffId = quote.Tariff.Id,
                Discount = quote.Discount
            };
            _data.Contracts.Add(contract);
            car.Status = "В аренде";
            _data.SaveContracts();
            _data.SaveCars();
            return contract;
        }

        public bool UpdateContract(Contract contract, DateTime start, DateTime end, int startMileage, out string error)
        {
            error = null;
            if (contract.Status != "Активен") { error = "Изменить можно только активный договор!"; return false; }
            var car = _data.GetCarById(contract.CarId);
            if (car == null) { error = "Автомобиль договора не найден!"; return false; }

            error = ValidateStartMileage(car, startMileage);
            if (error != null) return false;

            var quote = GetQuote(car, null, start, end, startMileage, startMileage, contract.Id, contract.Discount, TariffOf(contract, car));
            if (!quote.IsValid) { error = quote.Error; return false; }

            contract.StartDate = start;
            contract.EndDate = end;
            contract.StartMileage = startMileage;
            contract.TotalCost = quote.Cost;
            _data.SaveContracts();
            return true;
        }

        public bool CompleteContract(Contract contract, int endMileage, out string error)
        {
            error = null;
            if (contract.Status == "Завершен") { error = "Договор уже завершён!"; return false; }
            if (endMileage < contract.StartMileage) { error = "Конечный пробег не может быть меньше начального!"; return false; }

            var car = _data.GetCarById(contract.CarId);
            if (car == null) { error = "Автомобиль договора не найден!"; return false; }
            var tariff = TariffOf(contract, car);
            if (tariff == null) { error = "Для модели автомобиля не найден тариф!"; return false; }

            int days = GetDays(contract.StartDate, contract.EndDate);
            contract.TotalCost = Math.Round(_data.CalculateCost(tariff, days, contract.StartMileage, endMileage) * (1 - contract.Discount), 2);
            contract.EndMileage = endMileage;
            contract.Status = "Завершен";
            car.Status = "Свободен";
            car.Mileage = endMileage;
            _data.SaveContracts();
            _data.SaveCars();
            return true;
        }
    }
}
