using System.Diagnostics;
using System.Windows.Forms;

namespace AOC2023.Forms
{
    public partial class DaySelector : Form
    {
        private readonly List<DayBase> days;
        private readonly List<DayListItem> dayItems;
        private readonly TextBoxWriter writer;

        private int runningIndex = -1;
        private CancellationTokenSource? tokenSource = null;
        public bool IsRunning { get => runningIndex >= 0 || tokenSource != null; }

        public DaySelector()
        {
            InitializeComponent();
            ToolTip.SetToolTip(RunButton, "Run");
            ToolTip.SetToolTip(StopButton, "Halt");

            writer = new TextBoxWriter(OutputTextBox);
            var showOld = ShowVersionsCheck.Checked;

            // Find and add the modules for each day 
            var dayClasses = typeof(DayBase).Assembly.GetTypes().Where(
                t => t.BaseType == typeof(DayBase));
            days = dayClasses.Select(d => (DayBase)Activator.CreateInstance(d, writer)!)
                .OrderBy(d => d.DayNumber).ToList();
            dayItems = days.Select(d => new DayListItem(
                d, showOld || !d.Version.HasValue)).ToList();
            UpdateDayListBox();
        }

        private void UpdateDayListBox()
        {
            // Stop a currently running day that will be hidden
            /*if (runningIndex >= 0 && !dayItems[runningIndex].Visible)
            {
                Stop();
            }*/

            DayListBox.BeginUpdate();
            DayListBox.Items.Clear();
            foreach (DayListItem day in dayItems.Where(d => d.Visible))
            {
                DayListBox.Items.Add(day);
            }
            DayListBox.EndUpdate();
        }

        private async Task Run(int boxIndex)
        {

            RunButton.Enabled = false;
            OutputTextBox.Clear();
            StopRunning();

            // Update list box
            var item = (DayListItem)DayListBox.Items[boxIndex];
            item.Running = true;
            DayListBox.Items[boxIndex] = item;

            tokenSource = new CancellationTokenSource();
            runningIndex = item.Index;
            StopButton.Enabled = true;

            item.Day.PrintHeader();
            try
            {
                Stopwatch watch = Stopwatch.StartNew();
                await Task.Run(() => item.Day.Run(tokenSource.Token), tokenSource.Token);
                watch.Stop();
                PrintRuntime(watch.Elapsed);
            }
            catch (Exception ex)
            {
                PrintError(ex);
            }

            StopButton.Enabled = false;
            StopRunning();
            RunButton.Enabled = true;
        }

        private void StopRunning()
        {
            if (tokenSource != null)
            {
                tokenSource.Cancel();
                tokenSource = null;
            }
            if (runningIndex >= 0)
            {
                // Update list box
                var item = dayItems[runningIndex];
                item.Running = false;

                var boxIndex = DayListBox.Items.IndexOf(item);
                if (boxIndex >= 0)
                {
                    DayListBox.Items[boxIndex] = item;
                }
                runningIndex = -1;
            }
        }

        private void Stop()
        {
            StopButton.Enabled = false;
            StopRunning();
            writer.SetColor(Color.Red);
            writer.WriteLine("Stopped");
            RunButton.Enabled = true;
        }

        private void PrintRuntime(TimeSpan ts)
        {
            int mins = (int)ts.TotalMinutes;
            double secs = ts.Seconds + ts.Milliseconds / 1000d;
            writer.SetColor(Color.Gray);
            writer.WriteLine($"Finished in {mins}:{secs:0#.###}");
        }

        private void PrintError(Exception ex)
        {
            writer.SetColor(Color.Red);
            writer.WriteLine(ex.ToString());
        }

        private async void RunButton_Click(object sender, EventArgs e)
        {
            await Run(DayListBox.SelectedIndex);
        }

        private void StopButton_Click(object sender, EventArgs e)
        {
            Stop();
        }

        private async void DayListBox_DoubleClick(object sender, EventArgs e)
        {
            await Run(DayListBox.SelectedIndex);
        }

        private async void DayListBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !IsRunning)
            {
                await Run(DayListBox.SelectedIndex);
            }
            else if (e.KeyCode == Keys.Escape && IsRunning)
            {
                Stop();
            }
        }

        private void ShowVersionsCheck_CheckedChanged(object sender, EventArgs e)
        {
            var check = ShowVersionsCheck.Checked;
            dayItems.ForEach(d => d.Visible = check || !d.Day.Version.HasValue);
            UpdateDayListBox();
        }
    }
}
