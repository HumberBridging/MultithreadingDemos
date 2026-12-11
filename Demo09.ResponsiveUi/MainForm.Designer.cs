namespace Demo09ResponsiveUi;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    private System.Windows.Forms.Button btnBlocking;
    private System.Windows.Forms.Button btnTaskRun;
    private System.Windows.Forms.Button btnAwaitSequential;
    private System.Windows.Forms.Button btnAwaitParallel;
    private System.Windows.Forms.Button btnDeadlock;
    private System.Windows.Forms.Button btnCancel;
    private System.Windows.Forms.Button btnClear;
    private System.Windows.Forms.Button btnAsyncVoid;
    private System.Windows.Forms.CheckBox chkRealHttp;
    private System.Windows.Forms.Label lblStatus;
    private System.Windows.Forms.Label lblClock;
    private System.Windows.Forms.ProgressBar progress;
    private System.Windows.Forms.ListBox lstOutput;
    private System.Windows.Forms.Timer uiClock;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();

        this.btnBlocking = new System.Windows.Forms.Button();
        this.btnTaskRun = new System.Windows.Forms.Button();
        this.btnAwaitSequential = new System.Windows.Forms.Button();
        this.btnAwaitParallel = new System.Windows.Forms.Button();
        this.btnDeadlock = new System.Windows.Forms.Button();
        this.btnAsyncVoid = new System.Windows.Forms.Button();
        this.btnCancel = new System.Windows.Forms.Button();
        this.btnClear = new System.Windows.Forms.Button();
        this.chkRealHttp = new System.Windows.Forms.CheckBox();
        this.lblStatus = new System.Windows.Forms.Label();
        this.lblClock = new System.Windows.Forms.Label();
        this.progress = new System.Windows.Forms.ProgressBar();
        this.lstOutput = new System.Windows.Forms.ListBox();
        this.uiClock = new System.Windows.Forms.Timer(this.components);

        this.SuspendLayout();

        // --- row 1 -------------------------------------------------------
        this.btnBlocking.Location = new System.Drawing.Point(12, 12);
        this.btnBlocking.Size = new System.Drawing.Size(215, 44);
        this.btnBlocking.TabIndex = 0;
        this.btnBlocking.Text = "1. Blocking  (freezes the UI)";
        this.btnBlocking.UseVisualStyleBackColor = true;
        this.btnBlocking.Click += new System.EventHandler(this.btnBlocking_Click);

        this.btnTaskRun.Location = new System.Drawing.Point(233, 12);
        this.btnTaskRun.Size = new System.Drawing.Size(215, 44);
        this.btnTaskRun.TabIndex = 1;
        this.btnTaskRun.Text = "2. Task.Run  (responsive, but wrong for I/O)";
        this.btnTaskRun.UseVisualStyleBackColor = true;
        this.btnTaskRun.Click += new System.EventHandler(this.btnTaskRun_Click);

        this.btnAwaitSequential.Location = new System.Drawing.Point(454, 12);
        this.btnAwaitSequential.Size = new System.Drawing.Size(215, 44);
        this.btnAwaitSequential.TabIndex = 2;
        this.btnAwaitSequential.Text = "3. await  (one at a time)";
        this.btnAwaitSequential.UseVisualStyleBackColor = true;
        this.btnAwaitSequential.Click += new System.EventHandler(this.btnAwaitSequential_Click);

        this.btnAwaitParallel.Location = new System.Drawing.Point(675, 12);
        this.btnAwaitParallel.Size = new System.Drawing.Size(215, 44);
        this.btnAwaitParallel.TabIndex = 3;
        this.btnAwaitParallel.Text = "4. await + Task.WhenAll";
        this.btnAwaitParallel.UseVisualStyleBackColor = true;
        this.btnAwaitParallel.Click += new System.EventHandler(this.btnAwaitParallel_Click);

        // --- row 2 -------------------------------------------------------
        this.btnDeadlock.Location = new System.Drawing.Point(12, 62);
        this.btnDeadlock.Size = new System.Drawing.Size(215, 44);
        this.btnDeadlock.TabIndex = 4;
        this.btnDeadlock.Text = "5. .Result  (DEADLOCK - kills the app)";
        this.btnDeadlock.UseVisualStyleBackColor = true;
        this.btnDeadlock.Click += new System.EventHandler(this.btnDeadlock_Click);

        this.btnAsyncVoid.Location = new System.Drawing.Point(233, 62);
        this.btnAsyncVoid.Size = new System.Drawing.Size(215, 44);
        this.btnAsyncVoid.TabIndex = 5;
        this.btnAsyncVoid.Text = "6. async void  (unhandled crash)";
        this.btnAsyncVoid.UseVisualStyleBackColor = true;
        this.btnAsyncVoid.Click += new System.EventHandler(this.btnAsyncVoid_Click);

        this.btnCancel.Enabled = false;
        this.btnCancel.Location = new System.Drawing.Point(454, 62);
        this.btnCancel.Size = new System.Drawing.Size(105, 44);
        this.btnCancel.TabIndex = 6;
        this.btnCancel.Text = "Cancel";
        this.btnCancel.UseVisualStyleBackColor = true;
        this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);

        this.btnClear.Location = new System.Drawing.Point(565, 62);
        this.btnClear.Size = new System.Drawing.Size(104, 44);
        this.btnClear.TabIndex = 7;
        this.btnClear.Text = "Clear";
        this.btnClear.UseVisualStyleBackColor = true;
        this.btnClear.Click += new System.EventHandler(this.btnClear_Click);

        this.chkRealHttp.AutoSize = true;
        this.chkRealHttp.Location = new System.Drawing.Point(675, 76);
        this.chkRealHttp.Size = new System.Drawing.Size(200, 19);
        this.chkRealHttp.TabIndex = 8;
        this.chkRealHttp.Text = "Use real HTTP (needs internet)";
        this.chkRealHttp.UseVisualStyleBackColor = true;

        // --- status ------------------------------------------------------
        this.lblStatus.AutoSize = true;
        this.lblStatus.Location = new System.Drawing.Point(12, 118);
        this.lblStatus.Size = new System.Drawing.Size(40, 15);
        this.lblStatus.TabIndex = 9;
        this.lblStatus.Text = "Idle.";

        this.lblClock.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        this.lblClock.AutoSize = true;
        this.lblClock.Location = new System.Drawing.Point(700, 118);
        this.lblClock.Size = new System.Drawing.Size(190, 15);
        this.lblClock.TabIndex = 10;
        this.lblClock.Text = "UI heartbeat: --";

        this.progress.Anchor = System.Windows.Forms.AnchorStyles.Top
                             | System.Windows.Forms.AnchorStyles.Left
                             | System.Windows.Forms.AnchorStyles.Right;
        this.progress.Location = new System.Drawing.Point(12, 140);
        this.progress.Size = new System.Drawing.Size(878, 20);
        this.progress.TabIndex = 11;

        this.lstOutput.Anchor = System.Windows.Forms.AnchorStyles.Top
                              | System.Windows.Forms.AnchorStyles.Bottom
                              | System.Windows.Forms.AnchorStyles.Left
                              | System.Windows.Forms.AnchorStyles.Right;
        this.lstOutput.Font = new System.Drawing.Font("Consolas", 10F);
        this.lstOutput.FormattingEnabled = true;
        this.lstOutput.ItemHeight = 15;
        this.lstOutput.Location = new System.Drawing.Point(12, 170);
        this.lstOutput.Size = new System.Drawing.Size(878, 424);
        this.lstOutput.TabIndex = 12;

        this.uiClock.Interval = 100;
        this.uiClock.Tick += new System.EventHandler(this.uiClock_Tick);

        // --- form --------------------------------------------------------
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(902, 606);
        this.Controls.Add(this.lstOutput);
        this.Controls.Add(this.progress);
        this.Controls.Add(this.lblClock);
        this.Controls.Add(this.lblStatus);
        this.Controls.Add(this.chkRealHttp);
        this.Controls.Add(this.btnClear);
        this.Controls.Add(this.btnCancel);
        this.Controls.Add(this.btnAsyncVoid);
        this.Controls.Add(this.btnDeadlock);
        this.Controls.Add(this.btnAwaitParallel);
        this.Controls.Add(this.btnAwaitSequential);
        this.Controls.Add(this.btnTaskRun);
        this.Controls.Add(this.btnBlocking);
        this.MinimumSize = new System.Drawing.Size(918, 500);
        this.Name = "MainForm";
        this.Text = "SDBP 022 - Keeping the UI Responsive";

        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
