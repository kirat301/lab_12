using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace lab_12
{
    public class Product : INotifyPropertyChanged, IDataErrorInfo
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        private string name;
        private decimal price;
        private int quantity;
        private string category;
        private string description;
        public string Name
        {
            get => name;
            set
            {
                name = value;
                OnPropertyChanged(nameof(Name));
                OnPropertyChanged(nameof(IsFormValid));
            }
        }

        public decimal Price
        {
            get => price;
            set
            {
                price = value;
                OnPropertyChanged(nameof(Price));
                OnPropertyChanged(nameof(Total));
                OnPropertyChanged(nameof(IsFormValid));
            }
        }

        public int Quantity
        {
            get => quantity;
            set
            {
                quantity = value;
                OnPropertyChanged(nameof(Quantity));
                OnPropertyChanged(nameof(Quantity)); OnPropertyChanged(nameof(Total));
                OnPropertyChanged(nameof(IsFormValid));
            }
        }

        public string Category
        {
            get => category;
            set { category = value; }
        }

        public string Description
        {
            get => description;
            set { description = value; }
        }

        public decimal Total => Price * Quantity;

        public bool IsFormValid => !string.IsNullOrWhiteSpace(Name) && Price > 0 && Quantity >= 0;

        public int id { get; set; }

        public Product Clone()
        {
            return new Product
            {
                id = this.id,
                Name = this.Name,
                Price = this.Price,
                Quantity = this.Quantity,
                Category = this.Category,
                Description = this.Description
            };
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(Name) && Price > 0 && Quantity >= 0; // IsNullOrWhiteSpace вроде как пустоту проверяет
        }

        public override string ToString() => $"[{id}] {Name} — {Price} руб.";
        public string Error => null;

        public string this[string propertyName]
        {
            get
            {
                switch (propertyName)
                {
                    case nameof(Name):
                        if (string.IsNullOrWhiteSpace(Name))
                            return "Название обязательно для заполнения.";

                        if (Name.Length > 200)
                            return "Название не может превышать 200 символов.";
                        break;

                    case nameof(Price):
                        if (Price <= 0)
                            return "Цена должна быть положительным числом.";
                        break;

                    case nameof(Quantity):
                        if (Quantity < 0)
                            return "Количество не может быть отрицательным.";
                        break;
                }
                return null;
            }
        }
    }
}
