using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Forms;

public sealed class CategoryManagementForm : Form
{
    private readonly ConsultorioRepository _repository;
    private readonly Action? _onCategoriesChanged;
    private readonly TextBox _nameTextBox;
    private readonly TextBox _editNameTextBox;
    private readonly Button _addButton;
    private readonly Button _updateButton;
    private readonly Button _deactivateButton;
    private readonly ListView _categoriesListView;
    private readonly Label _statusLabel;
    private CategoriaGasto? _selectedCategory;

    public CategoryManagementForm(ConsultorioRepository repository, Action? onCategoriesChanged = null)
    {
        _repository = repository;
        _onCategoriesChanged = onCategoriesChanged;

        Text = "Administración de Categorías de Gastos";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(580, 520);
        BackColor = Color.White;

        _nameTextBox = new TextBox { Width = 260 };
        _addButton = new Button { AutoSize = true, Text = "Agregar Categoría" };
        _addButton.Click += (_, _) => AddCategory();

        _editNameTextBox = new TextBox { Width = 260, Enabled = false };
        _updateButton = new Button { AutoSize = true, Text = "Guardar Nombre", Enabled = false };
        _updateButton.Click += (_, _) => UpdateSelectedCategory();

        _deactivateButton = new Button { AutoSize = true, Text = "Desactivar Seleccionada", Enabled = false };
        _deactivateButton.Click += (_, _) => DeactivateSelectedCategory();

        _categoriesListView = new ListView
        {
            Dock = DockStyle.Fill,
            FullRowSelect = true,
            GridLines = true,
            HideSelection = false,
            MultiSelect = false,
            View = View.Details
        };
        _categoriesListView.Columns.Add("Categoría", 320);
        _categoriesListView.Columns.Add("Estado", 120);
        _categoriesListView.SelectedIndexChanged += (_, _) => OnSelectionChanged();

        _statusLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.DimGray,
            Margin = new Padding(0, 6, 0, 0)
        };

        Controls.Add(BuildLayout());
        ReloadCategories();
    }

    private Control BuildLayout()
    {
        var mainLayout = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            RowCount = 4
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Add Section
        var addGroup = new GroupBox
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Text = "Nueva Categoría",
            Padding = new Padding(10),
            Margin = new Padding(0, 0, 0, 10)
        };
        var addFlow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
        addFlow.Controls.Add(new Label { AutoSize = true, Text = "Nombre:", Margin = new Padding(0, 6, 6, 0) });
        addFlow.Controls.Add(_nameTextBox);
        addFlow.Controls.Add(_addButton);
        addGroup.Controls.Add(addFlow);

        // Edit / Action Section
        var editGroup = new GroupBox
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Text = "Editar / Acciones para la categoría seleccionada",
            Padding = new Padding(10),
            Margin = new Padding(0, 10, 0, 0)
        };
        var editFlow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
        editFlow.Controls.Add(new Label { AutoSize = true, Text = "Nombre:", Margin = new Padding(0, 6, 6, 0) });
        editFlow.Controls.Add(_editNameTextBox);
        editFlow.Controls.Add(_updateButton);
        editFlow.Controls.Add(_deactivateButton);
        editGroup.Controls.Add(editFlow);

        mainLayout.Controls.Add(addGroup, 0, 0);
        mainLayout.Controls.Add(_categoriesListView, 0, 1);
        mainLayout.Controls.Add(editGroup, 0, 2);
        mainLayout.Controls.Add(_statusLabel, 0, 3);

        return mainLayout;
    }

    private void OnSelectionChanged()
    {
        if (_categoriesListView.SelectedItems.Count > 0 && _categoriesListView.SelectedItems[0].Tag is CategoriaGasto category)
        {
            _selectedCategory = category;
            _editNameTextBox.Text = category.Nombre;
            _editNameTextBox.Enabled = category.Activo;
            _updateButton.Enabled = category.Activo;
            _deactivateButton.Enabled = category.Activo;
        }
        else
        {
            _selectedCategory = null;
            _editNameTextBox.Clear();
            _editNameTextBox.Enabled = false;
            _updateButton.Enabled = false;
            _deactivateButton.Enabled = false;
        }
    }

    private void AddCategory()
    {
        try
        {
            _repository.AddCategory(_nameTextBox.Text);
            _nameTextBox.Clear();
            ReloadCategories();
            _onCategoriesChanged?.Invoke();
            ShowStatus("Categoría agregada correctamente.", Color.SeaGreen);
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, Color.Firebrick);
        }
    }

    private void UpdateSelectedCategory()
    {
        if (_selectedCategory == null)
        {
            ShowStatus("Seleccioná una categoría para editar.", Color.Firebrick);
            return;
        }

        try
        {
            _repository.UpdateCategory(_selectedCategory.CategoriaId, _editNameTextBox.Text);
            ReloadCategories();
            _onCategoriesChanged?.Invoke();
            ShowStatus("Categoría actualizada correctamente.", Color.SeaGreen);
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, Color.Firebrick);
        }
    }

    private void DeactivateSelectedCategory()
    {
        if (_selectedCategory == null)
        {
            ShowStatus("Seleccioná una categoría para desactivarla.", Color.Firebrick);
            return;
        }

        try
        {
            _repository.DeactivateCategory(_selectedCategory.CategoriaId);
            ReloadCategories();
            _onCategoriesChanged?.Invoke();
            ShowStatus("Categoría desactivada correctamente.", Color.SeaGreen);
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, Color.Firebrick);
        }
    }

    private void ReloadCategories()
    {
        _categoriesListView.Items.Clear();

        foreach (var category in _repository.GetAllCategories())
        {
            var item = new ListViewItem(category.Nombre)
            {
                Tag = category
            };
            item.SubItems.Add(category.Activo ? "Activa" : "Inactiva");
            if (!category.Activo)
            {
                item.ForeColor = Color.Gray;
            }
            _categoriesListView.Items.Add(item);
        }

        OnSelectionChanged();
    }

    private void ShowStatus(string message, Color color)
    {
        _statusLabel.ForeColor = color;
        _statusLabel.Text = message;
    }
}
