using Energy_Project.Models;
using Energy_Project.Services;
using Energy_Project.Services.Interfaces;
using Moq;

namespace SmartHomeTests
{
    /// <summary>
    /// Юніт-тести для сервісу <see cref="DeviceService"/>, який керує увімкненням/вимкненням
    /// пристроїв розумного будинку та повертає список активних пристроїв.
    /// Залежність <see cref="IDeviceRepository"/> імітується за допомогою Moq.
    /// </summary>
    public class DeviceServiceTests
    {
        private readonly Mock<IDeviceRepository> _deviceRepo = new();
        private readonly DeviceService _service;

        /// <summary>
        /// Створює новий екземпляр сервісу з мок-репозиторієм перед кожним тестом.
        /// </summary>
        public DeviceServiceTests()
        {
            _service = new DeviceService(_deviceRepo.Object);
        }

        /// <summary>
        /// Допоміжний метод: формує тестовий набір пристроїв, частина з яких увімкнена.
        /// </summary>
        private static List<Device> CreateDevices() => new()
        {
            new Device { Id = 1, Name = "Холодильник", PowerUsageWatts = 150, IsOn = true },
            new Device { Id = 2, Name = "Пральна машина", PowerUsageWatts = 2000, IsOn = false },
            new Device { Id = 3, Name = "Бойлер", PowerUsageWatts = 1500, IsOn = true }
        };

        /// <summary>
        /// Assert.True: увімкнення вимкненого пристрою повертає true.

        [Fact]
        public void ToggleDevice_TurnOn_ReturnsTrue()
        {
            var device = new Device { Id = 2, Name = "Пральна машина", IsOn = false };
            _deviceRepo.Setup(r => r.GetById(2)).Returns(device);

            var result = _service.ToggleDevice(2, turnOn: true);

            Assert.True(result);
        }

        /// <summary>
        /// Assert.False: вимкнення увімкненого пристрою повертає false.
        /// </summary>
        [Fact]
        public void ToggleDevice_TurnOff_ReturnsFalse()
        {
            var device = new Device { Id = 1, Name = "Холодильник", IsOn = true };
            _deviceRepo.Setup(r => r.GetById(1)).Returns(device);

            var result = _service.ToggleDevice(1, turnOn: false);

            Assert.False(result);
        }

        /// <summary>
        /// Assert.NotEqual: після перемикання стан пристрою відрізняється від початкового.
        /// </summary>
        [Fact]
        public void ToggleDevice_ChangesDeviceState()
        {
            var device = new Device { Id = 3, Name = "Бойлер", IsOn = false };
            var initialState = device.IsOn;
            _deviceRepo.Setup(r => r.GetById(3)).Returns(device);

            _service.ToggleDevice(3, turnOn: true);

            Assert.NotEqual(initialState, device.IsOn);
        }

        /// <summary>
        /// Assert.Throws: якщо пристрій не знайдено (репозиторій повертає null),
        /// сервіс кидає ArgumentException.
        /// </summary>
        [Fact]
        public void ToggleDevice_DeviceNotFound_ThrowsArgumentException()
        {
            _deviceRepo.Setup(r => r.GetById(99)).Returns((Device?)null);

            Assert.Throws<ArgumentException>(() => _service.ToggleDevice(99, true));
        }

        /// <summary>
        /// Verify(..., Times.Never): якщо пристрій не знайдено,
        /// метод Update репозиторію не викликається жодного разу.
        /// </summary>
        [Fact]
        public void ToggleDevice_DeviceNotFound_NeverCallsUpdate()
        {
            _deviceRepo.Setup(r => r.GetById(99)).Returns((Device?)null);

            Assert.Throws<ArgumentException>(() => _service.ToggleDevice(99, true));

            _deviceRepo.Verify(r => r.Update(It.IsAny<Device>()), Times.Never());
        }

        /// <summary>
        /// It.Is(predicate): Update викликається саме з цим пристроєм (Id = 5)
        /// і з уже зміненим станом IsOn = true.
        /// </summary>
        [Fact]
        public void ToggleDevice_ExistingDevice_CallsUpdateWithChangedDevice()
        {
            var device = new Device { Id = 5, Name = "Кондиціонер", IsOn = false };
            _deviceRepo.Setup(r => r.GetById(5)).Returns(device);

            _service.ToggleDevice(5, turnOn: true);

            _deviceRepo.Verify(r => r.Update(It.Is<Device>(d => d.Id == 5 && d.IsOn)), Times.Once());
        }

        /// <summary>
        /// Assert.Contains: список активних пристроїв містить увімкнений пристрій
        /// і не містить вимкненого.
        /// </summary>
        [Fact]
        public void GetActiveDevices_ReturnsOnlyDevicesThatAreOn()
        {
            _deviceRepo.Setup(r => r.GetAll()).Returns(CreateDevices());

            var active = _service.GetActiveDevices().ToList();

            Assert.Contains(active, d => d.Name == "Бойлер");
            Assert.DoesNotContain(active, d => d.Name == "Пральна машина");
        }

        /// <summary>
        /// Assert.NotNull: якщо є увімкнені пристрої, сервіс повертає колекцію, а не null.
        /// </summary>
        [Fact]
        public void GetActiveDevices_SomeDevicesOn_ReturnsNotNull()
        {
            _deviceRepo.Setup(r => r.GetAll()).Returns(CreateDevices());

            var active = _service.GetActiveDevices();

            Assert.NotNull(active);
        }

        /// <summary>
        /// Assert.Empty: якщо всі пристрої вимкнені, сервіс повертає порожню колекцію.
        /// </summary>
        [Fact]
        public void GetActiveDevices_AllDevicesOff_ReturnsEmptyCollection()
        {
            var devices = CreateDevices();
            devices.ForEach(d => d.IsOn = false);
            _deviceRepo.Setup(r => r.GetAll()).Returns(devices);

            var active = _service.GetActiveDevices();

            Assert.Empty(active);
        }
    }
}
