using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KursoviyProjectHirich
{
    public class Order
    {
        [Key]
        public int Id { get; set; }
        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }
        public int DriverId { get; set; }
        [ForeignKey(nameof(DriverId))]
        public Driver? Driver { get; set; }
        public string PointA { get; set; }
        public string PointB { get; set; }
        public string CargoType { get; set; }
        public double WeightTons { get; set; }
        public double VolumeM3 { get; set; }
        public double DistanceKm { get; set; }
        public double TotalPrice { get; set; }
        public DateTime DeliveryDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string Status { get; set; } = "Нове замовлення";

        [NotMapped]
        public string DisplayInfo
        {
            get
            {
                string driverLabel = Driver?.DisplayInfo ?? "Не вказано";
                return $"{PointA} ➔ {PointB} | Дата: {DeliveryDate:dd.MM.yyyy} | {CargoType} ({WeightTons}т / {VolumeM3}м³) | Водій: {driverLabel} | {TotalPrice:N0} грн";
            }
        }
    }
}