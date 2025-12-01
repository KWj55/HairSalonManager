using System;
using System.Windows.Forms;
using System.Collections.Generic;
using HairSalonApp.Models;
using System.Reflection;
using System.Linq;

namespace HairSalonApp
{
    public partial class AddEditForm : Form
    {
        private string _entityTypeName;
        private object _entity; // For editing existing entity
        private AppDbContext _context; // To interact with the database

        // A dictionary to hold controls for easy access (e.g., TextBox for a property)
        private Dictionary<string, Control> _propertyControls = new Dictionary<string, Control>();
        
        // Constructor for adding a new entity
        public AddEditForm(string entityTypeName, AppDbContext context)
        {
            InitializeComponent();
            _entityTypeName = entityTypeName;
            _context = context;
            this.Text = $"{entityTypeName} 추가";
            GenerateControlsForType(Type.GetType($"HairSalonApp.Models.{entityTypeName}"), null); // Null for new entity
        }

        // Constructor for editing an existing entity
        public AddEditForm(string entityTypeName, AppDbContext context, object entity)
        {
            InitializeComponent();
            _entityTypeName = entityTypeName;
            _context = context;
            _entity = entity;
            this.Text = $"{entityTypeName} 수정";
            GenerateControlsForType(Type.GetType($"HairSalonApp.Models.{entityTypeName}"), entity);
        }

        // Dynamically generate controls based on the entity type's properties
        private void GenerateControlsForType(Type type, object entity)
        {
            pnlControls.Controls.Clear(); // Clear any existing controls
            _propertyControls.Clear(); // Clear existing control references

            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                 .Where(p =>
                                 {
                                     if (!p.CanWrite) return false;
                                     if (p.GetCustomAttribute<System.ComponentModel.DataAnnotations.KeyAttribute>() != null) return false;

                                     if (p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(ICollection<>)) return false;
                                     if (p.Name == "Customer" || p.Name == "HairDesigner" || p.Name == "DesignerService") return false;

                                     // Exclude foreign keys that are handled specially for HairReservation
                                     if (type == typeof(HairReservation) && (p.Name == "CustomerId" || p.Name == "DesignerId")) return false;

                                     return true;
                                 })
                                 .ToList();

            int yPos = 10;
            foreach (var prop in properties)
            {
                Label lbl = new Label();
                lbl.Text = prop.Name;
                lbl.Location = new System.Drawing.Point(10, yPos);
                lbl.AutoSize = true;
                pnlControls.Controls.Add(lbl);

                Control inputControl;
                if (prop.PropertyType == typeof(DateTime))
                {
                    DateTimePicker dtp = new DateTimePicker();
                    dtp.Format = DateTimePickerFormat.Short;
                    dtp.Location = new System.Drawing.Point(120, yPos);
                    dtp.Width = 150;
                    if (entity != null) dtp.Value = (DateTime)prop.GetValue(entity);
                    inputControl = dtp;
                }
                else if (prop.PropertyType == typeof(bool))
                {
                    CheckBox cb = new CheckBox();
                    cb.Location = new System.Drawing.Point(120, yPos);
                    cb.AutoSize = true;
                    if (entity != null) cb.Checked = (bool)prop.GetValue(entity);
                    inputControl = cb;
                }
                else if (prop.PropertyType.IsEnum)
                {
                    ComboBox cb = new ComboBox();
                    cb.Location = new System.Drawing.Point(120, yPos);
                    cb.Width = 150;
                    cb.DropDownStyle = ComboBoxStyle.DropDownList; // Ensure selection only
                    foreach (var enumValue in Enum.GetValues(prop.PropertyType))
                    {
                        cb.Items.Add(enumValue);
                    }
                    if (entity != null) cb.SelectedItem = prop.GetValue(entity);
                    inputControl = cb;
                }
                else // Default to TextBox for string, int, decimal, etc.
                {
                    TextBox tb = new TextBox();
                    tb.Location = new System.Drawing.Point(120, yPos);
                    tb.Width = 200;
                    if (entity != null && prop.GetValue(entity) != null)
                    {
                        tb.Text = prop.GetValue(entity).ToString();
                    }
                    inputControl = tb;
                }
                pnlControls.Controls.Add(inputControl);
                _propertyControls.Add(prop.Name, inputControl); // Store control for later retrieval

                yPos += 30; // Move down for the next control
            }

            // Special handling for HairReservation foreign keys
            if (_entityTypeName == "HairReservation")
            {
                // CustomerId
                Label lblCustomer = new Label();
                lblCustomer.Text = "Customer";
                lblCustomer.Location = new System.Drawing.Point(10, yPos);
                lblCustomer.AutoSize = true;
                pnlControls.Controls.Add(lblCustomer);

                ComboBox cmbCustomer = new ComboBox();
                cmbCustomer.Location = new System.Drawing.Point(120, yPos);
                cmbCustomer.Width = 200;
                cmbCustomer.DropDownStyle = ComboBoxStyle.DropDownList;
                var customers = _context.Customer.ToList();
                cmbCustomer.DataSource = customers;
                cmbCustomer.DisplayMember = "Name";
                cmbCustomer.ValueMember = "CustomerId";
                pnlControls.Controls.Add(cmbCustomer);
                _propertyControls.Add("CustomerId", cmbCustomer); // Store with original property name

                if (entity != null)
                {
                    var reservation = (HairReservation)entity;
                    cmbCustomer.SelectedValue = reservation.CustomerId;
                }
                yPos += 30;

                // DesignerId
                Label lblDesigner = new Label();
                lblDesigner.Text = "Designer";
                lblDesigner.Location = new System.Drawing.Point(10, yPos);
                lblDesigner.AutoSize = true;
                pnlControls.Controls.Add(lblDesigner);

                ComboBox cmbDesigner = new ComboBox();
                cmbDesigner.Location = new System.Drawing.Point(120, yPos);
                cmbDesigner.Width = 200;
                cmbDesigner.DropDownStyle = ComboBoxStyle.DropDownList;
                var designers = _context.HairDesigner.ToList();
                cmbDesigner.DataSource = designers;
                cmbDesigner.DisplayMember = "Name";
                cmbDesigner.ValueMember = "DesignerId";
                pnlControls.Controls.Add(cmbDesigner);
                _propertyControls.Add("DesignerId", cmbDesigner); // Store with original property name

                if (entity != null)
                {
                    var reservation = (HairReservation)entity;
                    cmbDesigner.SelectedValue = reservation.DesignerId;
                }
                yPos += 30;
            }

            // Adjust form size based on number of controls if necessary
            this.Height = Math.Max(200, yPos + 80); // Minimum height or height based on controls + buttons
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                Type entityType = Type.GetType($"HairSalonApp.Models.{_entityTypeName}");
                object newOrUpdatedEntity = _entity ?? Activator.CreateInstance(entityType);

                foreach (var propEntry in _propertyControls)
                {
                    string propName = propEntry.Key;
                    Control control = propEntry.Value;
                    PropertyInfo prop = entityType.GetProperty(propName);

                    if (prop == null) continue;

                    object value = null;
                    if (control is TextBox tb)
                    {
                        if (prop.PropertyType == typeof(decimal))
                        {
                            if (decimal.TryParse(tb.Text, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal decValue))
                            {
                                value = decValue;
                            }
                            else
                            {
                                MessageBox.Show($"'{prop.Name}' 필드에 올바른 숫자를 입력하세요.", "입력 오류", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }
                        }
                        else
                        {
                            value = Convert.ChangeType(tb.Text, prop.PropertyType);
                        }
                    }
                    else if (control is DateTimePicker dtp)
                    {
                        value = dtp.Value;
                    }
                    else if (control is CheckBox cb)
                    {
                        value = cb.Checked;
                    }
                    else if (control is ComboBox cbb)
                    {
                        if (prop.PropertyType == typeof(int) && cbb.SelectedValue != null) // For foreign key IDs
                        {
                            value = (int)cbb.SelectedValue;
                        }
                        else
                        {
                            value = cbb.SelectedItem;
                        }
                    }

                    prop.SetValue(newOrUpdatedEntity, value);
                }

                if (_entity == null) // Add mode
                {
                    _context.Add(newOrUpdatedEntity);
                }
                else // Edit mode
                {
                    // Attach the entity and mark it as modified if it's not already tracked
                    _context.Entry(_entity).CurrentValues.SetValues(newOrUpdatedEntity);
                    _context.Entry(_entity).State = Microsoft.EntityFrameworkCore.EntityState.Modified;
                }
                
                _context.SaveChanges();
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"데이터 저장 중 오류 발생: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                // Optionally log the full exception:
                // Console.WriteLine(ex.ToString());
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
