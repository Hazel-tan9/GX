using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConnectorInspection.Core;
using ConnectorInspection.Data;
using ConnectorInspection.Hardware;
using ConnectorInspection.Models;
using ConnectorInspection.Services;

namespace ConnectorInspection
{
    public partial class MainForm : Form
    {
        private InspectionService _inspectionService;
        private CameraControl _cameraControl;
        private PinInspect _pinInspect;
        private DebrisInspect _debrisInspect;
        private DataManager _dataManager;
        private Traceability _traceability;
        private ExportService _exportService;
        private PLCCommunication _plcCommunication;
        private LightController _lightController;

        private InspectionParameters _parameters;
        private string _currentBatchId;
        private bool _isRunning;

        private Label lblStatus;
        private Label lblProgress;
        private ProgressBar progressBar;
        private PictureBox pictureBoxPreview;
        private Button btnStartInspection;
        private Button btnStopInspection;
        private Button btnCreateBatch;
        private Button btnExportData;
        private Button btnViewHistory;
        private TextBox txtBatchInfo;
        private RichTextBox txtLog;
        private ListView listViewResults;
        private GroupBox grpStatistics;

        public MainForm()
        {
            InitializeComponent();
            InitializeInspectionSystem();
        }

        private void InitializeComponent()
        {
            this.Text = "?????????????????????";
            this.Size = new Size(1400, 900);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(1200, 700);

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Padding = new Padding(10)
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 30F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));

            var previewPanel = new GroupBox { Text = "??????", Dock = DockStyle.Fill, Padding = new Padding(5) };
            pictureBoxPreview = new PictureBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, SizeMode = PictureBoxSizeMode.Zoom };
            previewPanel.Controls.Add(pictureBoxPreview);

            var controlPanel = new GroupBox { Text = "???????", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var controlLayout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };

            btnCreateBatch = new Button { Text = "??????????", Width = 180, Height = 35, Margin = new Padding(0, 0, 0, 10) };
            btnStartInspection = new Button { Text = "??????", Width = 180, Height = 40, BackColor = Color.LightGreen, Font = new Font("Microsoft YaHei", 11F, FontStyle.Bold), Margin = new Padding(0, 0, 0, 10) };
            btnStopInspection = new Button { Text = "?????", Width = 180, Height = 35, Enabled = false, BackColor = Color.LightCoral, Margin = new Padding(0, 0, 0, 10) };
            btnExportData = new Button { Text = "?????????", Width = 180, Height = 35, Margin = new Padding(0, 0, 0, 10) };
            btnViewHistory = new Button { Text = "????????", Width = 180, Height = 35, Margin = new Padding(0, 0, 0, 10) };

            controlLayout.Controls.AddRange(new Control[] { btnCreateBatch, btnStartInspection, btnStopInspection, btnExportData, btnViewHistory });
            controlPanel.Controls.Add(controlLayout);

            var infoPanel = new GroupBox { Text = "???????", Dock = DockStyle.Fill, Padding = new Padding(5) };
            txtBatchInfo = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 9F) };
            infoPanel.Controls.Add(txtBatchInfo);

            var logPanel = new GroupBox { Text = "???????", Dock = DockStyle.Fill, Padding = new Padding(5) };
            txtLog = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, ScrollBars = RichTextBoxScrollBars.Vertical, Font = new Font("Consolas", 9F), BackColor = Color.Black, ForeColor = Color.LimeGreen };
            logPanel.Controls.Add(txtLog);

            var resultsPanel = new GroupBox { Text = "?????????", Dock = DockStyle.Fill, Padding = new Padding(5) };
            listViewResults = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true };
            listViewResults.Columns.Add("???", 50);
            listViewResults.Columns.Add("??????ID", 100);
            listViewResults.Columns.Add("??????", 150);
            listViewResults.Columns.Add("??", 70);
            listViewResults.Columns.Add("??????", 60);
            listViewResults.Columns.Add("????????", 70);
            listViewResults.Columns.Add("???(ms)", 80);
            resultsPanel.Controls.Add(listViewResults);

            grpStatistics = new GroupBox { Text = "??????", Dock = DockStyle.Fill, Padding = new Padding(5) };
            lblStatus = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Microsoft YaHei", 12F, FontStyle.Bold) };
            grpStatistics.Controls.Add(lblStatus);

            var progressPanel = new GroupBox { Text = "????", Dock = DockStyle.Fill, Padding = new Padding(5) };
            progressBar = new ProgressBar { Dock = DockStyle.Fill, Height = 25 };
            lblProgress = new Label { Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleLeft, Height = 20 };
            progressPanel.Controls.AddRange(new Control[] { progressBar, lblProgress });

            mainLayout.Controls.Add(previewPanel, 0, 0);
            mainLayout.Controls.Add(controlPanel, 1, 0);
            mainLayout.Controls.Add(resultsPanel, 0, 1);
            mainLayout.Controls.Add(logPanel, 1, 1);
            mainLayout.Controls.Add(grpStatistics, 0, 2);
            mainLayout.Controls.Add(progressPanel, 1, 2);

            this.Controls.Add(mainLayout);

            btnCreateBatch.Click += BtnCreateBatch_Click;
            btnStartInspection.Click += BtnStartInspection_Click;
            btnStopInspection.Click += BtnStopInspection_Click;
            btnExportData.Click += BtnExportData_Click;
            btnViewHistory.Click += BtnViewHistory_Click;
            listViewResults.DoubleClick += ListViewResults_DoubleClick;
            this.FormClosing += MainForm_FormClosing;
        }

        private async void InitializeInspectionSystem()
        {
            try
            {
                LogMessage("?????????...", Color.Yellow);

                _parameters = new InspectionParameters
                {
                    MaxConnectorSizeMm = 70.0,
                    PinTiltThresholdDeg = 2.0,
                    PinOffsetThresholdMm = 0.1,
                    DebrisMinAreaPixels = 25,
                    DebrisMaxDiameterMm = 0.2,
                    DebrisMinEnvelopeMm = 0.5,
                    DetectionConfidenceThreshold = 0.7,
                    MaxPinTiltTimeMs = 3000,
                    MaxDebrisDetectTimeMs = 3000,
                    MaxTotalTimeMs = 6000
                };

                var cameraConfig = new CameraConfig
                {
                    CameraId = "CAM_001",
                    Width = 2448,
                    Height = 2048,
                    PixelSizeUm = 3.45,
                    ExposureTimeUs = 5000,
                    TriggerMode = TriggerMode.Software
                };

                _cameraControl = new CameraControl(cameraConfig);
                _pinInspect = new PinInspect(_parameters);
                _debrisInspect = new DebrisInspect(_parameters);
                _dataManager = new DataManager("ConnectorInspection.db");
                _traceability = new Traceability(_dataManager);
                _exportService = new ExportService(_dataManager, _traceability);

                _inspectionService = new InspectionService(
                    _cameraControl, _pinInspect, _debrisInspect, 
                    _dataManager, _traceability, _parameters);

                _inspectionService.OnProgressChanged += (s, e) => UpdateProgress(e.Percent, e.Message);
                _inspectionService.OnInspectionCompleted += (s, e) => OnInspectionCompleted(e);
                _inspectionService.OnError += (s, e) => LogMessage($"????: {e}", Color.Red);
                _inspectionService.OnPerformanceUpdate += (s, e) => UpdatePerformanceMetrics(e);
                _inspectionService.OnInspectionStateChanged += (s, isRunning) =>
                {
                    _isRunning = isRunning;
                    UpdateUIState();
                };

                await _inspectionService.InitializeAsync();

                LogMessage("??????????!", Color.Green);
                LogMessage($"????????: ???????={_parameters.PinTiltThresholdDeg}??, ??????={_parameters.PinOffsetThresholdMm}mm", Color.White);
                LogMessage($"          ?????????????={_parameters.DebrisMinAreaPixels}px, ??????={_parameters.DebrisMaxDiameterMm}mm", Color.White);
                LogMessage($"          ???????: ?????{_parameters.MaxPinTiltTimeMs}ms, ???????{_parameters.MaxDebrisDetectTimeMs}ms, ????{_parameters.MaxTotalTimeMs}ms", Color.White);

                UpdateUIState();
            }
            catch (Exception ex)
            {
                LogMessage($"??????????: {ex.Message}", Color.Red);
                MessageBox.Show($"??????????: {ex.Message}", "????", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnCreateBatch_Click(object sender, EventArgs e)
        {
            using (var dialog = new Form())
            {
                dialog.Text = "??????????";
                dialog.Size = new Size(400, 300);
                dialog.StartPosition = FormStartPosition.CenterParent;

                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), RowCount = 5, ColumnCount = 2 };
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

                layout.Controls.Add(new Label { Text = "??????:", Anchor = AnchorStyles.Left }, 0, 0);
                var txtProductModel = new TextBox { Dock = DockStyle.Fill }; layout.Controls.Add(txtProductModel, 1, 0);
                layout.Controls.Add(new Label { Text = "??????:", Anchor = AnchorStyles.Left }, 0, 1);
                var txtBatchNumber = new TextBox { Dock = DockStyle.Fill }; layout.Controls.Add(txtBatchNumber, 1, 1);
                layout.Controls.Add(new Label { Text = "?????ID:", Anchor = AnchorStyles.Left }, 0, 2);
                var txtOperatorId = new TextBox { Dock = DockStyle.Fill }; layout.Controls.Add(txtOperatorId, 1, 2);

                var btnOK = new Button { Text = "???", DialogResult = DialogResult.OK, Width = 80 };
                var btnCancel = new Button { Text = "???", DialogResult = DialogResult.Cancel, Width = 80 };
                var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Fill };
                btnPanel.Controls.AddRange(new Control[] { btnOK, btnCancel });
                layout.Controls.Add(btnPanel, 0, 4);
                layout.SetColumnSpan(btnPanel, 2);

                dialog.Controls.Add(layout);
                dialog.AcceptButton = btnOK;
                dialog.CancelButton = btnCancel;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        string batchId = await _dataManager.CreateBatchAsync(
                            txtProductModel.Text,
                            txtBatchNumber.Text,
                            string.IsNullOrWhiteSpace(txtOperatorId.Text) ? null : txtOperatorId.Text);

                        _currentBatchId = batchId;
                        txtBatchInfo.Text = $"????ID: {batchId}\n??????: {txtProductModel.Text}\n??????: {txtBatchNumber.Text}\n?????: {txtOperatorId.Text ?? "-"}\n???????: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";

                        LogMessage($"????????????? - ID: {batchId}", Color.Cyan);
                        listViewResults.Items.Clear();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"???????????: {ex.Message}", "????", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        LogMessage($"???????????: {ex.Message}", Color.Red);
                    }
                }
            }
        }

        private async void BtnStartInspection_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_currentBatchId))
            {
                MessageBox.Show("???????????!", "???", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                btnStartInspection.Enabled = false;
                btnStopInspection.Enabled = true;
                LogMessage("??????...", Color.Yellow);

                string connectorId = $"CONN_{DateTime.Now:HHmmssfff}";
                
                var result = await _inspectionService.InspectConnectorAsync(_currentBatchId, connectorId);

                AddResultToListView(result);

                if (result.Status == InspectionStatus.Failed)
                {
                    LogMessage($"? ????????! ????{result.TotalDefectCount}?????", Color.Red);
                    
                    string defectDetails = GetDefectDetails(result);
                    MessageBox.Show(defectDetails, "????? - NG", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    LogMessage($"? ??????! ???: {result.TotalInspectionTimeMs:F1}ms", Color.Green);
                }
            }
            catch (Exception ex)
            {
                LogMessage($"?????????: {ex.Message}", Color.Red);
                MessageBox.Show($"??????: {ex.Message}", "????", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnStartInspection.Enabled = true;
                btnStopInspection.Enabled = false;
            }
        }

        private async void BtnStopInspection_Click(object sender, EventArgs e)
        {
            try
            {
                await _inspectionService.StopInspectionAsync();
                LogMessage("???????", Color.Yellow);
            }
            catch (Exception ex)
            {
                LogMessage($"????????: {ex.Message}", Color.Red);
            }
        }

        private async void BtnExportData_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_currentBatchId))
            {
                MessageBox.Show("??????????????!", "???", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var dialog = new SaveFileDialog
                {
                    Filter = "ZIP???|*.zip",
                    FileName = $"Batch_{_currentBatchId}_{DateTime.Now:yyyyMMdd_HHmmss}.zip",
                    Title = "?????????"
                })
                {
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        LogMessage("????????????...", Color.Yellow);

                        string zipPath = await _exportService.ExportBatchToZipAsync(
                            _currentBatchId,
                            includeImages: true,
                            includeReport: true,
                            reportFormat: ReportFormat.HTML);

                        if (!string.IsNullOrEmpty(zipPath))
                        {
                            LogMessage($"? ????????????: {zipPath}", Color.Green);
                            MessageBox.Show($"???????!\n????: {zipPath}", "???", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            
                            if (MessageBox.Show("??????????", "???", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                            {
                                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{zipPath}\"");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogMessage($"???????: {ex.Message}", Color.Red);
                MessageBox.Show($"???????: {ex.Message}", "????", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnViewHistory_Click(object sender, EventArgs e)
        {
            using (var historyForm = new Form())
            {
                historyForm.Text = "?????????";
                historyForm.Size = new Size(900, 600);
                historyForm.StartPosition = FormStartPosition.CenterParent;

                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), RowCount = 3, ColumnCount = 1 };
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 90F));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));

                var filterPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight };
                filterPanel.Controls.Add(new Label { Text = "????ID:", Width = 60, Margin = new Padding(5) });
                var txtFilterBatch = new TextBox { Width = 200 }; filterPanel.Controls.Add(txtFilterBatch);
                filterPanel.Controls.Add(new Label { Text = "??????:", Width = 70, Margin = new Padding(5) });
                var dtpStart = new DateTimePicker { Width = 150, Format = DateTimePickerFormat.Short }; filterPanel.Controls.Add(dtpStart);
                filterPanel.Controls.Add(new Label { Text = "???????:", Width = 70, Margin = new Padding(5) });
                var dtpEnd = new DateTimePicker { Width = 150, Format = DateTimePickerFormat.Short }; filterPanel.Controls.Add(dtpEnd);
                var btnSearch = new Button { Text = "???", Width = 80, Margin = new Padding(10, 5, 0, 5) }; filterPanel.Controls.Add(btnSearch);

                var lvHistory = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true };
                lvHistory.Columns.Add("???ID", 280);
                lvHistory.Columns.Add("??????ID", 100);
                lvHistory.Columns.Add("??????", 150);
                lvHistory.Columns.Add("??", 60);
                lvHistory.Columns.Add("?????", 60);
                lvHistory.Columns.Add("???(ms)", 80);

                var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Fill };
                var btnExportSelected = new Button { Text = "??????????", Width = 120 }; btnPanel.Controls.Add(btnExportSelected);
                var btnClose = new Button { Text = "???", Width = 80, DialogResult = DialogResult.Cancel }; btnPanel.Controls.Add(btnClose);

                layout.Controls.Add(filterPanel, 0, 0);
                layout.Controls.Add(lvHistory, 1, 0);
                layout.Controls.Add(btnPanel, 2, 0);
                historyForm.Controls.Add(layout);

                btnSearch.Click += async (s, args) =>
                {
                    lvHistory.Items.Clear();
                    string batchId = string.IsNullOrWhiteSpace(txtFilterBatch.Text) ? null : txtFilterBatch.Text;
                    var results = await _dataManager.QueryInspectionsAsync(batchId, dtpStart.Value.Date, dtpEnd.Value.Date.AddDays(1));

                    int index = 1;
                    foreach (var result in results)
                    {
                        var item = new ListViewItem(new[]
                        {
                            result.Id,
                            result.ConnectorId ?? "-",
                            result.InspectionTime.ToString("yyyy-MM-dd HH:mm:ss"),
                            result.Status.ToString(),
                            result.TotalDefectCount.ToString(),
                            result.TotalInspectionTimeMs.ToString("F1")
                        });
                        item.Tag = result;
                        item.BackColor = result.Status == InspectionStatus.Failed ? Color.MistyRose : Color.White;
                        lvHistory.Items.Add(item);
                        index++;
                    }
                };

                historyForm.ShowDialog(this);
            }
        }

        private void ListViewResults_DoubleClick(object sender, EventArgs e)
        {
            if (listViewResults.SelectedItems.Count > 0)
            {
                var item = listViewResults.SelectedItems[0];
                var result = item.Tag as InspectionResult;
                
                if (result != null && !string.IsNullOrEmpty(result.AnnotatedImagePath) && File.Exists(result.AnnotatedImagePath))
                {
                    using (var image = new Bitmap(result.AnnotatedImagePath))
                    {
                        pictureBoxPreview.Image?.Dispose();
                        pictureBoxPreview.Image = new Bitmap(image);
                    }
                }
            }
        }

        private void OnInspectionCompleted(InspectionResult result)
        {
            if (!string.IsNullOrEmpty(result.AnnotatedImagePath) && File.Exists(result.AnnotatedImagePath))
            {
                try
                {
                    using (var image = new Bitmap(result.AnnotatedImagePath))
                    {
                        pictureBoxPreview.Image?.Dispose();
                        pictureBoxPreview.Image = new Bitmap(image);
                    }
                }
                catch { }
            }
        }

        private void AddResultToListView(InspectionResult result)
        {
            var item = new ListViewItem(new[]
            {
                (listViewResults.Items.Count + 1).ToString(),
                result.ConnectorId ?? "-",
                result.InspectionTime.ToString("HH:mm:ss"),
                result.Status.ToString(),
                result.PinDefects.Count.ToString(),
                result.DebrisDefects.Count.ToString(),
                result.TotalInspectionTimeMs.ToString("F0")
            });
            
            item.Tag = result;
            item.BackColor = result.Status == InspectionStatus.Failed ? Color.MistyRose : Color.White;
            listViewResults.Items.Add(item);
            listViewResults.EnsureVisible(listViewResults.Items.Count - 1);
        }

        private string GetDefectDetails(InspectionResult result)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"?????: ????? (NG)");
            sb.AppendLine($"???????: {result.TotalDefectCount}");
            sb.AppendLine($"?????: {result.TotalInspectionTimeMs:F1}ms");

            if (result.PinDefects.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("??????????:");
                foreach (var pin in result.PinDefects)
                {
                    sb.AppendLine($"  - ??????: {pin.TiltAngleDeg:F2}??, ?????: {pin.OffsetMagnitude:F3}mm, ?????: {pin.Confidence:P0}");
                }
            }

            if (result.DebrisDefects.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("????????????:");
                foreach (var debris in result.DebrisDefects)
                {
                    sb.AppendLine($"  - ????: {debris.Classification}, ???: {debris.EquivalentDiameterMm:F3}mm, ?????: {debris.Confidence:P0}");
                }
            }

            return sb.ToString();
        }

        private void UpdateProgress(int percent, string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateProgress(percent, message)));
                return;
            }

            progressBar.Value = Math.Min(percent, 100);
            lblProgress.Text = message;
        }

        private void UpdatePerformanceMetrics(PerformanceMetrics metrics)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdatePerformanceMetrics(metrics)));
                return;
            }

            string statusText = metrics.IsWithinSpec 
                ? $"? ???????? ({metrics.TotalTimeMs:F0}/{metrics.TargetTimeMs:F0}ms)" 
                : $"? ?????? ({metrics.TotalTimeMs:F0}/{metrics.TargetTimeMs:F0}ms)";

            lblStatus.Text = $"{statusText} | ????:{metrics.PinInspectionTimeMs:F0}ms | ??????:{metrics.DebrisInspectionTimeMs:F0}ms | ????:{metrics.Efficiency:F0}%";
            lblStatus.ForeColor = metrics.IsWithinSpec ? Color.Green : Color.Orange;
        }

        private void UpdateUIState()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateUIState));
                return;
            }

            btnStartInspection.Enabled = !_isRunning && !string.IsNullOrEmpty(_currentBatchId);
            btnStopInspection.Enabled = _isRunning;
        }

        private void LogMessage(string message, Color color)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => LogMessage(message, color)));
                return;
            }

            string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            txtLog.AppendText($"[{timestamp}] {message}\n");
            txtLog.ScrollToCaret();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_isRunning)
            {
                if (MessageBox.Show("????????????????????????", "???", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
                {
                    e.Cancel = true;
                    return;
                }

                _inspectionService?.StopInspectionAsync().Wait(TimeSpan.FromSeconds(3));
            }

            _inspectionService?.Dispose();
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
