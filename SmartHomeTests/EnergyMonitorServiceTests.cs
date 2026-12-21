using Energy_Project.Models;
using Energy_Project.Services;
using Energy_Project.Services.Interfaces;
using Moq;

namespace SmartHomeTests
{
    /// <summary>
    /// Юніт-тести для сервісу <see cref="EnergyMonitorService"/>, який рахує поточне
    /// споживання енергії, перевіряє перевищення ліміту тарифного плану та змінює ліміт.
    /// Усі залежності імітуються за допомогою Moq.
    /// </summary>
    public class EnergyMonitorServiceTests
    {
        private readonly Mock<IDeviceRepository> _deviceRepo = new();
        private readonly Mock<IEnergyPlanRepository> _planRepo = new();
        private readonly Mock<INotificationService> _notify = new();
        private readonly EnergyMonitorService _service;

        /// <summary>
        /// Створює сервіс з трьома мок-залежностями перед кожним тестом.
        /// </summary>
        public EnergyMonitorServiceTests()
        {
            _service = new EnergyMonitorService(_deviceRepo.Object, _planRepo.Object, _notify.Object);
        }

        /// <summary>
        /// Допоміжний метод: налаштовує репозиторій на повернення увімкнених пристроїв
        /// із заданою потужністю (у ватах).
        /// </summary>
        private void SetupActiveDevices(params double[] watts)
        {
            var devices = watts
                .Select((w, i) => new Device { Id = i + 1, Name = $"Device {i + 1}", PowerUsageWatts = w, IsOn = true })
                .ToList();
            _deviceRepo.Setup(r => r.GetAll()).Returns(devices);
        }

        /// <summary>
        /// Допоміжний метод: налаштовує репозиторій планів на повернення плану з заданим лімітом.
        /// </summary>
        private EnergyPlan SetupPlan(double dailyLimitKwh)
        {
            var plan = new EnergyPlan { DailyLimitKwh = dailyLimitKwh, LastReset = DateTime.Today };
            _planRepo.Setup(r => r.GetCurrentPlan()).Returns(plan);
            return plan;
        }

        /// <summary>
        /// [Theory] / [InlineData]: перевіряє переведення сумарної потужності увімкнених
        /// пристроїв з ватів у кВт для різних наборів даних.
        /// </summary>
        [Theory]
        [InlineData(1500.0, 500.0, 2.0)]
        [InlineData(100.0, 150.0, 0.25)]
        [InlineData(0.0, 0.0, 0.0)]
        public void CalculateCurrentUsageKwh_ActiveDevices_ReturnsSumInKwh(double w1, double w2, double expectedKwh)
        {
            SetupActiveDevices(w1, w2);

            var usage = _service.CalculateCurrentUsageKwh();

            Assert.Equal(expectedKwh, usage, precision: 3);
        }

        /// <summary>
        /// Assert.Equal: вимкнені пристрої не враховуються в розрахунку споживання
        /// (1000 Вт + 500 Вт увімкнені, 5000 Вт вимкнений → 1.5 кВт).
        /// </summary>
        [Fact]
        public void CalculateCurrentUsageKwh_IgnoresDevicesThatAreOff()
        {
            _deviceRepo.Setup(r => r.GetAll()).Returns(new List<Device>
            {
                new() { Id = 1, PowerUsageWatts = 1000, IsOn = true },
                new() { Id = 2, PowerUsageWatts = 5000, IsOn = false },
                new() { Id = 3, PowerUsageWatts = 500, IsOn = true }
            });

            var usage = _service.CalculateCurrentUsageKwh();

            Assert.Equal(1.5, usage, precision: 3);
        }

        /// <summary>
        /// It.IsAny: якщо споживання (3 кВт) перевищує ліміт (2 кВт),
        /// сповіщення надсилається (з будь-яким текстом) рівно один раз.
        /// </summary>
        [Fact]
        public void CheckForOverload_UsageAboveLimit_SendsAlert()
        {
            SetupActiveDevices(2000, 1000);
            SetupPlan(2.0);

            _service.CheckForOverload();

            _notify.Verify(n => n.SendAlert(It.IsAny<string>()), Times.Once());
        }

        /// <summary>
        /// Verify(..., Times.Exactly(n)): при трьох перевірках поточний план
        /// читається з репозиторію рівно 3 рази.
        /// </summary>
        [Fact]
        public void CheckForOverload_CalledThreeTimes_ReadsPlanExactlyThreeTimes()
        {
            SetupActiveDevices(500);
            SetupPlan(10.0);

            _service.CheckForOverload();
            _service.CheckForOverload();
            _service.CheckForOverload();

            _planRepo.Verify(r => r.GetCurrentPlan(), Times.Exactly(3));
        }

        /// <summary>
        /// Verify(..., Times.AtLeastOnce): перевірка перевантаження хоча б один раз
        /// звертається до репозиторію пристроїв.
        /// </summary>
        [Fact]
        public void CheckForOverload_ReadsDevicesAtLeastOnce()
        {
            SetupActiveDevices(100);
            SetupPlan(10.0);

            _service.CheckForOverload();

            _deviceRepo.Verify(r => r.GetAll(), Times.AtLeastOnce());
        }

        /// <summary>
        /// Verify(): новий ліміт зберігається — метод UpdatePlan викликано з поточним планом,
        /// у якому вже встановлено нове значення.
        /// </summary>
        [Fact]
        public void UpdateEnergyLimit_SavesPlanWithNewLimit()
        {
            var plan = SetupPlan(10.0);

            _service.UpdateEnergyLimit(15.5);

            _planRepo.Verify(r => r.UpdatePlan(plan));
            Assert.Equal(15.5, plan.DailyLimitKwh);
        }
    }
}
