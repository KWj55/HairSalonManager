using HairSalonApp.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Reflection;
using System.ComponentModel;
using ScottPlot;
using ScottPlot.Palettes;

namespace HairSalonApp
{
    public partial class MainForm : Form
    {
        private readonly AppDbContext _context;

        private string _currentSortColumn = "";
        private SortOrder _sortDirection = SortOrder.Ascending;
        private IEnumerable<object> _currentDisplayData = new List<object>(); // To hold the data currently displayed

        public MainForm()
        {
            InitializeComponent();
            _context = new AppDbContext();
            this.dataGridViewReservations.ColumnHeaderMouseClick += new System.Windows.Forms.DataGridViewCellMouseEventHandler(this.dataGridViewReservations_ColumnHeaderMouseClick);
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click); // Subscribe to Add button click
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click); // Subscribe to Edit button click
            this.btnDelete.Click += new System.EventHandler(this.btnDelete_Click); // Subscribe to Delete button click
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            InitializeTableSelector();
            LoadSelectedTable(); // Load the default selected table
            LoadChartData(); // Load data into the chart
            LoadMonthlyServiceChart(); // 최근 12개월 기준 시술이 가장 많았던 달
            LoadTopDesignerChart(); // 시술횟수가 가장 많은 디자이너
            LoadTopServiceChart(); // 시술 횟수가 가장 많은 시술
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            string selectedTable = comboBoxTables.SelectedItem.ToString();
            using (AddEditForm addForm = new AddEditForm(selectedTable, _context))
            {
                if (addForm.ShowDialog() == DialogResult.OK)
                {
                    LoadSelectedTable(); // Refresh data after adding
                }
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dataGridViewReservations.SelectedRows.Count == 0)
            {
                MessageBox.Show("수정할 행을 선택해주세요.", "선택 필요", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Assuming single row selection for editing
            object selectedRowData = dataGridViewReservations.SelectedRows[0].DataBoundItem;
            string selectedTable = comboBoxTables.SelectedItem.ToString();
            int entityId = -1; // Default to invalid ID

            // Use reflection to get the ID from the anonymous type
            PropertyInfo idProperty = selectedRowData.GetType().GetProperty("Id");

            if (idProperty != null && idProperty.PropertyType == typeof(int))
            {
                entityId = (int)idProperty.GetValue(selectedRowData);
            }
            else
            {
                MessageBox.Show("선택된 행에서 ID를 가져올 수 없습니다.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            object entityToEdit = _context.HairReservation
                                           .Include(r => r.Customer)
                                           .Include(r => r.HairDesigner)
                                           .FirstOrDefault(r => r.ReservationId == entityId);

            if (entityToEdit == null)
            {
                MessageBox.Show("수정할 데이터를 찾을 수 없습니다.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Create a new DbContext for the AddEditForm to avoid tracking issues
            using (var editContext = new AppDbContext())
            {
                // Re-fetch the entity in the new context to ensure it's tracked
                object entityToEditInNewContext = editContext.HairReservation
                                                              .Include(r => r.Customer)
                                                              .Include(r => r.HairDesigner)
                                                              .FirstOrDefault(r => r.ReservationId == entityId);

                if (entityToEditInNewContext == null)
                {
                    MessageBox.Show("수정할 데이터를 다시 로드할 수 없습니다.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                using (AddEditForm editForm = new AddEditForm(selectedTable, editContext, entityToEditInNewContext))
                {
                    if (editForm.ShowDialog() == DialogResult.OK)
                    {
                        LoadSelectedTable(); // Refresh data after editing
                    }
                }
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dataGridViewReservations.SelectedRows.Count == 0)
            {
                MessageBox.Show("삭제할 행을 선택해주세요.", "선택 필요", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show("선택된 행을 정말로 삭제하시겠습니까?", "삭제 확인", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            {
                return;
            }

            object selectedRowData = dataGridViewReservations.SelectedRows[0].DataBoundItem;
            string selectedTable = comboBoxTables.SelectedItem.ToString();
            int entityId = -1; // Default to invalid ID

            string idPropertyName = "Id"; // This is the property name in the anonymous type
            PropertyInfo idProperty = selectedRowData.GetType().GetProperty(idPropertyName);

            if (idProperty != null && idProperty.PropertyType == typeof(int))
            {
                entityId = (int)idProperty.GetValue(selectedRowData);
            }
            else
            {
                MessageBox.Show("선택된 행에서 ID를 가져올 수 없습니다.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                object entityToDelete = _context.HairReservation.Find(entityId);

                if (entityToDelete != null)
                {
                    _context.Remove(entityToDelete);
                    _context.SaveChanges();
                    MessageBox.Show("선택된 행이 삭제되었습니다.", "삭제 완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadSelectedTable(); // Refresh data after deleting
                }
                else
                {
                    MessageBox.Show("삭제할 데이터를 찾을 수 없습니다.", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"데이터 삭제 중 오류 발생: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void InitializeTableSelector()
        {
            comboBoxTables.Items.Add("HairReservation");
            comboBoxTables.SelectedItem = "HairReservation"; // Default selection
            comboBoxTables.DropDownStyle = ComboBoxStyle.DropDownList; // Make it non-editable
            comboBoxTables.SelectedIndexChanged += ComboBoxTables_SelectedIndexChanged;
        }

        private void ComboBoxTables_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadSelectedTable();
        }

        private IEnumerable<object> LoadHairReservations()
        {
            // Using AsNoTracking() for read-only data improves performance
            var reservation = _context.HairReservation
                .AsNoTracking()
                .Include(r => r.Customer)
                .Include(r => r.HairDesigner)
                .ToList(); // Order will be applied by sorting logic later

            // Select data into a custom format for display
            var displayData = reservation.Select(r => new
            {
                Id = r.ReservationId,
                날짜 = r.ReservationDate,
                고객명 = r.Customer?.Name,
                디자이너명 = r.HairDesigner?.Name,
                시술 = r.StyleMemo,
                가격 = r.Cost,
                상태 = r.Status
            });
            return displayData;
        }

        private void LoadSelectedTable()
        {
            string selectedTable = comboBoxTables.SelectedItem.ToString();
            lblReservations.Text = selectedTable + " 현황"; // Update label text

            _currentSortColumn = ""; // Reset sorting when changing tables
            _sortDirection = SortOrder.Ascending; // Reset sorting direction

            switch (selectedTable)
            {
                case "HairReservation":
                    _currentDisplayData = LoadHairReservations();
                    break;
                case "Customer":
                    _currentDisplayData = LoadCustomers();
                    break;
                case "HairDesigner":
                    _currentDisplayData = LoadHairDesigners();
                    break;
                default:
                    _currentDisplayData = new List<object>(); // Clear data
                    break;
            }
            ApplySortAndSetDataSource(_currentDisplayData); // Apply initial load/sort
        }

        private IEnumerable<object> LoadCustomers()
        {
            var customers = _context.Customer
                .AsNoTracking()
                .ToList();

            var displayData = customers.Select(c => new
            {
                c.CustomerId,
                c.Name,
                c.Phone,
                c.RegisteredDate,
                c.Point
            });
            return displayData;
        }

        private IEnumerable<object> LoadHairDesigners()
        {
            var designers = _context.HairDesigner
                .AsNoTracking()
                .ToList();

            var displayData = designers.Select(d => new
            {
                d.DesignerId,
                d.Name,
                d.Position,
                d.AvailableServices
            });
            return displayData;
        }

        private void ApplySortAndSetDataSource(IEnumerable<object> data)
        {
            if (string.IsNullOrEmpty(_currentSortColumn))
            {
                dataGridViewReservations.DataSource = data.ToList();
                return;
            }

            var property = data.FirstOrDefault()?.GetType().GetProperty(_currentSortColumn);
            if (property == null)
            {
                dataGridViewReservations.DataSource = data.ToList(); // Fallback if property not found
                return;
            }

            // Using reflection for sorting
            var sortedData = _sortDirection == SortOrder.Ascending
                ? data.OrderBy(item => property.GetValue(item, null)).ToList()
                : data.OrderByDescending(item => property.GetValue(item, null)).ToList();

            dataGridViewReservations.DataSource = sortedData;

            // Set glyph for sorting indicator
            foreach (DataGridViewColumn column in dataGridViewReservations.Columns)
            {
                column.HeaderCell.SortGlyphDirection = SortOrder.None;
            }

            // Check if the column exists and is not null before setting the SortGlyphDirection
            DataGridViewColumn sortedColumn = dataGridViewReservations.Columns[_currentSortColumn];
            if (sortedColumn != null)
            {
                sortedColumn.HeaderCell.SortGlyphDirection = _sortDirection;
            }

            // Reapply column widths, as setting DataSource can reset them
            AdjustColumnWidths(dataGridViewReservations, comboBoxTables.SelectedItem.ToString());
        }

        private void dataGridViewReservations_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (dataGridViewReservations.Columns.Count == 0) return;

            string clickedColumnName = dataGridViewReservations.Columns[e.ColumnIndex].Name;

            if (_currentSortColumn == clickedColumnName)
            {
                // Toggle sort direction
                _sortDirection = (_sortDirection == SortOrder.Ascending) ? SortOrder.Descending : SortOrder.Ascending;
            }
            else
            {
                // New column clicked, set to ascending
                _currentSortColumn = clickedColumnName;
                _sortDirection = SortOrder.Ascending;
            }

            ApplySortAndSetDataSource(_currentDisplayData); // Reapply sort to the current data
        }

        private void AdjustColumnWidths(DataGridView dgv, string tableName)
        {
            if (dgv.Columns.Count == 0) return;

            switch (tableName)
            {
                case "HairReservation":
                    dgv.Columns["Id"].Width = 50;
                    dgv.Columns["날짜"].Width = 150;
                    dgv.Columns["고객명"].Width = 100;
                    dgv.Columns["디자이너명"].Width = 100;
                    dgv.Columns["시술"].Width = 120;
                    dgv.Columns["가격"].Width = 80;
                    dgv.Columns["상태"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    break;
                case "Customer":
                    dgv.Columns["CustomerId"].Width = 80;
                    dgv.Columns["Name"].Width = 120;
                    dgv.Columns["Phone"].Width = 150;
                    dgv.Columns["RegisteredDate"].Width = 150;
                    dgv.Columns["Point"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    break;
                case "HairDesigner":
                    dgv.Columns["DesignerId"].Width = 80;
                    dgv.Columns["Name"].Width = 120;
                    dgv.Columns["Position"].Width = 100;
                    dgv.Columns["AvailableServices"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    break;
            }
        }

        private void LoadChartData()
        {
            try
            {
                // Get the past 12 months of data
                var today = DateTime.Today;
                var startDate = today.AddMonths(-11).AddDays(1 - today.Day); // First day of 12 months ago
                var endDate = today;

                // Group by month and calculate total revenue
                var revenueData = _context.HairReservation
                    .Where(r => r.ReservationDate >= startDate && r.ReservationDate <= endDate)
                    .GroupBy(r => new { r.ReservationDate.Year, r.ReservationDate.Month })
                    .OrderBy(g => g.Key.Year)
                    .ThenBy(g => g.Key.Month)
                    .Select(g => new
                    {
                        YearMonth = new DateTime(g.Key.Year, g.Key.Month, 1),
                        TotalRevenue = g.Sum(r => r.Cost)
                    })
                    .ToList();

                if (revenueData.Count > 0)
                {
                    // Prepare data for the bar chart
                    double[] monthValues = revenueData.Select(d => (double)d.TotalRevenue).ToArray();
                    double[] monthPositions = Enumerable.Range(0, revenueData.Count).Select(i => (double)i).ToArray();

                    // Clear the plot
                    formsPlot1.Plot.Clear();

                    // Create bar chart with ScottPlot 5
                    var bars = formsPlot1.Plot.Add.Bars(monthPositions, monthValues);
                    bars.ValueLabelStyle.IsVisible = true;

                    formsPlot1.Plot.Title("최근 월별(12달) 매출 현황");
                    formsPlot1.Plot.XLabel("월");
                    formsPlot1.Plot.YLabel("매출액 (원)");

                    // Set font for Title and Axis Labels
                    formsPlot1.Plot.Axes.Title.Label.FontName = "맑은 고딕";
                    formsPlot1.Plot.Axes.Bottom.Label.FontName = "맑은 고딕"; // X-axis label
                    formsPlot1.Plot.Axes.Left.Label.FontName = "맑은 고딕";   // Y-axis label

                    
                    // Set X-axis ticks manually with Korean month labels
                    var ticks = new List<ScottPlot.Tick>();
                    string[] koreanMonths = { "1월", "2월", "3월", "4월", "5월", "6월", "7월", "8월", "9월", "10월", "11월", "12월" };
                    for (int i = 0; i < revenueData.Count; i++)
                    {
                        int monthNum = revenueData[i].YearMonth.Month - 1;
                        ticks.Add(new ScottPlot.Tick(i, koreanMonths[monthNum]));
                    }
                    formsPlot1.Plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(ticks.ToArray());
                    // Set all label fonts to Korean font
                    formsPlot1.Plot.Axes.Bottom.TickLabelStyle.FontName = "맑은 고딕";
                    formsPlot1.Plot.Axes.Bottom.TickLabelStyle.FontSize = 10;
                    formsPlot1.Plot.Axes.Left.TickLabelStyle.FontName = "맑은 고딕";
                    formsPlot1.Plot.Axes.Left.TickLabelStyle.FontSize = 10;



                    // Set bar value label font
                    bars.ValueLabelStyle.FontName = "맑은 고딕";
                    bars.ValueLabelStyle.FontSize = 10;

                    // Refresh the plot
                    formsPlot1.Refresh();
                }
                else
                {
                    MessageBox.Show("표시할 예약 데이터가 없습니다.", "정보", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"차트 데이터 로드 중 오류가 발생했습니다: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 최근 12개월 기준 시술이 가장 많았던 달
        private void LoadMonthlyServiceChart()
        {
            try
            {
                var today = DateTime.Today;
                var startDate = today.AddMonths(-11).AddDays(1 - today.Day);
                var endDate = today;

                var monthlyServiceData = _context.HairReservation
                    .Where(r => r.ReservationDate >= startDate && r.ReservationDate <= endDate)
                    .GroupBy(r => new { r.ReservationDate.Year, r.ReservationDate.Month })
                    .OrderBy(g => g.Key.Year)
                    .ThenBy(g => g.Key.Month)
                    .Select(g => new
                    {
                        YearMonth = new DateTime(g.Key.Year, g.Key.Month, 1),
                        ServiceCount = g.Count()
                    })
                    .ToList();

                if (monthlyServiceData.Count > 0)
                {
                    double[] monthValues = monthlyServiceData.Select(d => (double)d.ServiceCount).ToArray();
                    double[] monthPositions = Enumerable.Range(0, monthlyServiceData.Count).Select(i => (double)i).ToArray();

                    formsPlot2.Plot.Clear();

                    var bars = formsPlot2.Plot.Add.Bars(monthPositions, monthValues);
                    bars.ValueLabelStyle.IsVisible = true;

                    formsPlot2.Plot.Title("최근 12개월 월별 시술 횟수");
                    formsPlot2.Plot.XLabel("월");
                    formsPlot2.Plot.YLabel("시술 횟수");

                    formsPlot2.Plot.Axes.Title.Label.FontName = "맑은 고딕";
                    formsPlot2.Plot.Axes.Bottom.Label.FontName = "맑은 고딕";
                    formsPlot2.Plot.Axes.Left.Label.FontName = "맑은 고딕";

                    var ticks = new List<ScottPlot.Tick>();
                    string[] koreanMonths = { "1월", "2월", "3월", "4월", "5월", "6월", "7월", "8월", "9월", "10월", "11월", "12월" };
                    for (int i = 0; i < monthlyServiceData.Count; i++)
                    {
                        int monthNum = monthlyServiceData[i].YearMonth.Month - 1;
                        ticks.Add(new ScottPlot.Tick(i, koreanMonths[monthNum]));
                    }
                    formsPlot2.Plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(ticks.ToArray());
                    formsPlot2.Plot.Axes.Bottom.TickLabelStyle.FontName = "맑은 고딕";
                    formsPlot2.Plot.Axes.Bottom.TickLabelStyle.FontSize = 10;
                    formsPlot2.Plot.Axes.Left.TickLabelStyle.FontName = "맑은 고딕";
                    formsPlot2.Plot.Axes.Left.TickLabelStyle.FontSize = 10;

                    bars.ValueLabelStyle.FontName = "맑은 고딕";
                    bars.ValueLabelStyle.FontSize = 10;

                    formsPlot2.Refresh();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"월별 시술 차트 로드 중 오류가 발생했습니다: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 시술횟수가 가장 많은 디자이너
        private void LoadTopDesignerChart()
        {
            try
            {
                var designerData = _context.HairReservation
                    .Include(r => r.HairDesigner)
                    .Where(r => r.HairDesigner != null)
                    .GroupBy(r => new { r.DesignerId, r.HairDesigner.Name })
                    .Select(g => new
                    {
                        DesignerName = g.Key.Name,
                        ServiceCount = g.Count()
                    })
                    .OrderByDescending(d => d.ServiceCount)
                    .Take(10) // 상위 10명
                    .ToList();

                if (designerData.Count > 0)
                {
                    formsPlot3.Plot.Clear();

                    // PieSlice 객체 목록 생성
                    List<ScottPlot.PieSlice> slices = new();
                    var palette = new Category10();
                    
                    for (int i = 0; i < designerData.Count; i++)
                    {
                        var item = designerData[i];
                        slices.Add(new ScottPlot.PieSlice()
                        {
                            Value = item.ServiceCount,
                            FillColor = palette.GetColor(i),                        
                            //Label = $"{item.DesignerName} ({item.ServiceCount}회)",
                            Label = $"{item.DesignerName}",
                            LegendText = $"{item.DesignerName} ({item.ServiceCount}회)"
                        });
                    }

                    // 파이 차트 생성
                    var pie = formsPlot3.Plot.Add.Pie(slices);

                    //차트 테두리 제거
                    formsPlot3.Plot.Axes.Frameless();
                    formsPlot3.Plot.HideGrid();

                    //빈공간 생성하여 차트를 좌측으로 이동
                    //formsPlot3.Plot.Layout.Fixed(new ScottPlot.PixelPadding(200, 10, 10, 10));
                    
                    //pie.ShowSliceLabels = true; // 레이블 표시 켜기
                    pie.SliceLabelDistance = 0.6; // 0.5는 중앙, 1.0은 끝, 1.0 이상은 바깥쪽

                    //레이블, 레전드 폰트 설정
                    foreach (var slice in pie.Slices)
                    {
                        slice.LabelStyle.FontSize = 10;
                        slice.LabelStyle.ForeColor = Colors.White;
                        slice.LabelStyle.Bold = true;
                        slice.LabelStyle.FontName = "맑은 고딕";
                    }

                    formsPlot3.Plot.Legend.FontName = "맑은 고딕";

                    formsPlot3.Plot.Title("시술 횟수가 가장 많은 디자이너");
                    formsPlot3.Plot.Axes.Title.Label.FontName = "맑은 고딕";

                    formsPlot3.Refresh();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"디자이너 차트 로드 중 오류가 발생했습니다: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 시술 횟수가 가장 많은 시술
        private void LoadTopServiceChart()
        {
            try
            {
                var serviceData = _context.HairReservation
                    .Where(r => !string.IsNullOrEmpty(r.StyleMemo))
                    .GroupBy(r => r.StyleMemo)
                    .Select(g => new
                    {
                        ServiceName = g.Key,
                        ServiceCount = g.Count()
                    })
                    .OrderByDescending(s => s.ServiceCount)
                    .Take(10) // 상위 10개
                    .ToList();

                if (serviceData.Count > 0)
                {
                    formsPlot4.Plot.Clear();

                    // PieSlice 객체 목록 생성
                    List<ScottPlot.PieSlice> slices = new();
                    var palette = new Category10();

                    
                    
                    for (int i = 0; i < serviceData.Count; i++)
                    {
                        var item = serviceData[i];
                        string serviceName = item.ServiceName ?? "기타";
                        slices.Add(new ScottPlot.PieSlice()
                        {
                            Value = item.ServiceCount,
                            FillColor = palette.GetColor(i),
                            Label = $"{serviceName}",
                            LegendText = $"{serviceName} ({item.ServiceCount}회)"
                        });
                    }

                    // 파이 차트 생성
                    var pie = formsPlot4.Plot.Add.Pie(slices);
                    
                    //차트 테두리 제거
                    formsPlot4.Plot.Axes.Frameless();
                    formsPlot4.Plot.HideGrid();

                    //빈공간 생성하여 차트를 좌측으로 이동
                    //formsPlot4.Plot.Layout.Fixed(new ScottPlot.PixelPadding(200, 10, 10, 10));

                    //pie.ShowSliceLabels = true; // 레이블 표시 켜기
                    pie.SliceLabelDistance = 0.6; // 0.5는 중앙, 1.0은 끝, 1.0 이상은 바깥쪽    

                    // 파이 차트 레이블 폰트 설정 (각 슬라이스의 Label 폰트)
                    // Plot의 기본 폰트 설정
                    foreach (var slice in pie.Slices)
                    {
                        slice.LabelStyle.FontSize = 10;
                        slice.LabelStyle.ForeColor = Colors.White;
                        slice.LabelStyle.Bold = true;
                        slice.LabelStyle.FontName = "맑은 고딕";
                    }

                    formsPlot4.Plot.Legend.FontName = "맑은 고딕";

                    formsPlot4.Plot.Title("시술 횟수가 가장 많은 시술");
                    formsPlot4.Plot.Axes.Title.Label.FontName = "맑은 고딕";

                    formsPlot4.Refresh();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"시술 차트 로드 중 오류가 발생했습니다: {ex.Message}", "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            _context.Dispose();
        }
    }
}
