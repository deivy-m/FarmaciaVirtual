using System.Collections.ObjectModel;

namespace FarmaciaVirtual;

public partial class MenuPage : ContentPage
{
    private ObservableCollection<Medicina> _medicinas;
    private readonly DatabaseService _databaseService;

    public MenuPage()
    {
        InitializeComponent();
        _databaseService = new DatabaseService();
        _medicinas = new ObservableCollection<Medicina>();
        MedicinasCollectionView.ItemsSource = _medicinas;
        LoadMedicinas();
    }

    private async void LoadMedicinas()
    {
        var medicinas = await _databaseService.GetMedicinasAsync();
        _medicinas.Clear();
        foreach (var medicina in medicinas)
        {
            // Reiniciamos la cantidad visual a 0
            medicina.Cantidad = 0;
            medicina.PropertyChanged += OnMedicinaPropertyChanged;
            _medicinas.Add(medicina);
        }
    }

    private void OnMedicinaPropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Medicina.Subtotal))
        {
            UpdateTotal();
        }
    }

    private void OnIncrementClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Medicina medicina)
        {
            medicina.Cantidad++;
        }
    }

    private void OnDecrementClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Medicina medicina)
        {
            if (medicina.Cantidad > 0)
            {
                medicina.Cantidad--;
            }
        }
    }

    private void UpdateTotal()
    {
        var total = _medicinas.Sum(m => m.Subtotal);
        lblTotal.Text = $"Total: ${total:F2}";
    }

    private async void OnGenerarFacturaClicked(object sender, EventArgs e)
    {
        var medicinasSeleccionadas = _medicinas.Where(m => m.Cantidad > 0).ToList();

        if (!medicinasSeleccionadas.Any())
        {
            await DisplayAlert("Error", "Seleccione al menos una medicina", "OK");
            return;
        }

        // --- CÁLCULOS ---
        decimal subtotal = medicinasSeleccionadas.Sum(m => m.Subtotal);
        decimal descuento = 0;

        // Si el subtotal supera $50, aplicamos 5% de descuento
        if (subtotal > 50)
        {
            descuento = subtotal * 0.05m;
        }

        // Calculamos la base imponible (subtotal - descuento)
        decimal baseImponible = subtotal - descuento;

        // Calculamos IVA sobre la base con descuento
        decimal impuesto = baseImponible * 0.12m;

        decimal total = baseImponible + impuesto;

        var factura = new Factura
        {
            NumeroFactura = $"FAC-{DateTime.Now:yyyyMMddHHmmss}",
            Fecha = DateTime.Now,
            Subtotal = subtotal,
            Descuento = descuento, // Guardamos el valor
            Impuesto = impuesto,
            Total = total
        };

        var facturaId = await _databaseService.SaveFacturaAsync(factura, medicinasSeleccionadas);
        factura.Id = facturaId;

        await Navigation.PushAsync(new FacturaPage(factura));
    }
}