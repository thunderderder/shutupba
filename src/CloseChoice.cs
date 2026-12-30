using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

internal enum CloseAction { Ask, Tray, Exit }

internal sealed class CloseChoice : Surface
{
    private readonly RadioButton tray;
    private readonly CheckBox remember;
    internal CloseAction Choice { get { return tray.Checked ? CloseAction.Tray : CloseAction.Exit; } }
    internal bool Remember { get { return remember.Checked; } }

    internal CloseChoice(bool active)
    {
        Text = "闭嘴吧";
        Icon = Symbol();
        ShowInTaskbar = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(D(394), D(298));
        Caption(this, "关闭窗口后怎么做？", 21, 12, 350, 38, 21, Ink, true);
        Panel panel = Put(this, new Panel { BackColor = Color.White }, 20, 61, 354, 130);
        Design.RoundControl(panel, D(14));
        tray = Option(panel, "最小化到托盘", active ?
            "继续检测，摄像头保持开启。" : "保留后台运行，摄像头仍然关闭。", 6);
        RadioButton exit = Option(panel, "退出程序", "停止检测，释放摄像头并退出。", 66);
        exit.Checked = true;
        remember = Put(this, new CheckBox {
            Text = "下次不再询问", Checked = false, ForeColor = Ink, Cursor = Cursors.Hand
        }, 24, 198, 180, 31);
        Button cancel = Btn(this, "取消", 168, 242, 92, 38, false, delegate { DialogResult = DialogResult.Cancel; });
        Button ok = Btn(this, "确定", 270, 242, 104, 38, true, delegate { DialogResult = DialogResult.OK; });
        CancelButton = cancel;
        AcceptButton = ok;
    }

    private RadioButton Option(Panel panel, string title, string help, int y)
    {
        RadioButton radio = Put(panel, new RadioButton {
            Text = title, Font = Face(15, true), ForeColor = Ink, Cursor = Cursors.Hand
        }, 16, y, 317, 29);
        Label caption = Caption(panel, help, 36, y+28, 305, 23, 13, Muted);
        caption.Cursor = Cursors.Hand;
        caption.Click += delegate { radio.Checked = true; radio.Focus(); };
        return radio;
    }
}

internal sealed class ClosePreference
{
    private readonly string path;
    private CloseAction action;
    private readonly ToolStripMenuItem[] items = new ToolStripMenuItem[3];

    internal ClosePreference(string file, ContextMenuStrip menu)
    {
        path = file;
        try
        {
            if (File.Exists(path)) {
                string value = File.ReadAllText(path).Trim();
                if (value == "Tray") action = CloseAction.Tray;
                else if (value == "Exit") action = CloseAction.Exit;
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        var group = new ToolStripMenuItem("关闭主窗口时");
        string[] labels = { "每次询问", "最小化到托盘", "退出程序" };
        for (int i = 0; i < labels.Length; i++)
        {
            CloseAction selected = (CloseAction)i;
            var item = new ToolStripMenuItem(labels[i]);
            items[i] = item;
            item.Click += delegate { Save(selected); };
            group.DropDownItems.Add(item);
        }
        menu.Items.Add(group);
        UpdateChecks();
    }

    private void UpdateChecks()
    {
        for (int i = 0; i < items.Length; i++) items[i].Checked = i == (int)action;
    }

    private void Save(CloseAction selected)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, selected.ToString());
            action = selected;
            UpdateChecks();
        }
        catch (Exception ex)
        {
            if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
            MessageBox.Show("无法保存关闭选项，原设置未更改。", "闭嘴吧", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // Ask is also returned when the user cancels. In that case the owner stays open.
    internal CloseAction Resolve(Form owner, bool active)
    {
        if (action != CloseAction.Ask) return action;
        using (var dialog = new CloseChoice(active))
        {
            if (dialog.ShowDialog(owner) != DialogResult.OK) return CloseAction.Ask;
            if (dialog.Remember) Save(dialog.Choice);
            return dialog.Choice;
        }
    }
}
