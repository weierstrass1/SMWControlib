
namespace SMWControlibControls.GraphicsControls
{
    partial class FrameOptimizerDialog
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.frameShower = new System.Windows.Forms.PictureBox();
            this.cancel = new System.Windows.Forms.Button();
            this.hweight = new System.Windows.Forms.ComboBox();
            this.poseSeconds = new System.Windows.Forms.ComboBox();
            this.label1 = new System.Windows.Forms.Label();
            this.run = new System.Windows.Forms.Button();
            this.label3 = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.frameCounter = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.frameShower)).BeginInit();
            this.SuspendLayout();
            // 
            // frameShower
            // 
            this.frameShower.Location = new System.Drawing.Point(12, 12);
            this.frameShower.Name = "frameShower";
            this.frameShower.Size = new System.Drawing.Size(256, 256);
            this.frameShower.TabIndex = 0;
            this.frameShower.TabStop = false;
            // 
            // cancel
            // 
            this.cancel.Location = new System.Drawing.Point(426, 126);
            this.cancel.Margin = new System.Windows.Forms.Padding(3, 9, 3, 3);
            this.cancel.Name = "cancel";
            this.cancel.Size = new System.Drawing.Size(130, 40);
            this.cancel.TabIndex = 1;
            this.cancel.Text = "Cancel";
            this.cancel.UseVisualStyleBackColor = true;
            // 
            // 
            this.hweight.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.hweight.Items.AddRange(new object[] {
            "1",
            "1.1",
            "1.2",
            "1.3",
            "1.4",
            "1.5",
            "1.6",
            "1.7",
            "1.8",
            "1.9",
            "2"});
            this.hweight.Location = new System.Drawing.Point(470, 78);
            this.hweight.Name = "hweight";
            this.hweight.Size = new System.Drawing.Size(86, 28);
            this.hweight.TabIndex = 4;
            // 
            // poseSeconds
            //
            this.poseSeconds.Location = new System.Drawing.Point(440, 40);
            this.poseSeconds.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.poseSeconds.Items.AddRange(new object[] {
                "5 seconds", "10 seconds", "20 seconds", "30 seconds",
                "45 seconds", "1 minute", "5 minutes", "10 minutes"});
            this.poseSeconds.Name = "poseSeconds";
            this.poseSeconds.Size = new System.Drawing.Size(116, 28);
            this.poseSeconds.TabIndex = 5;
            //
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(283, 12);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(156, 20);
            this.label1.TabIndex = 6;
            this.label1.Text = "Optimization Options";
            // 
            // 
            // 
            // run
            // 
            this.run.Location = new System.Drawing.Point(287, 126);
            this.run.Margin = new System.Windows.Forms.Padding(3, 9, 3, 3);
            this.run.Name = "run";
            this.run.Size = new System.Drawing.Size(130, 40);
            this.run.TabIndex = 7;
            this.run.Text = "Run";
            this.run.UseVisualStyleBackColor = true;
            // 
            // label2
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(283, 44);
            this.label3.Margin = new System.Windows.Forms.Padding(3, 9, 3, 3);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(181, 20);
            this.label3.TabIndex = 9;
            this.label3.Text = "Max. search time";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(283, 82);
            this.label4.Margin = new System.Windows.Forms.Padding(3, 9, 3, 3);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(125, 20);
            this.label4.TabIndex = 10;
            this.label4.Text = "Heuristic Weight";
            // 
            // frameCounter
            // 
            this.frameCounter.AutoSize = true;
            this.frameCounter.Location = new System.Drawing.Point(12, 280);
            this.frameCounter.Margin = new System.Windows.Forms.Padding(3, 9, 3, 3);
            this.frameCounter.Name = "frameCounter";
            this.frameCounter.Size = new System.Drawing.Size(85, 20);
            this.frameCounter.TabIndex = 11;
            this.frameCounter.Text = "Frame: 0/0";
            // 
            // FrameOptimizerDialog
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(571, 312);
            this.acrossPoses = new System.Windows.Forms.CheckBox
            {
                Text = "Find shared tiles across poses",
                Location = new System.Drawing.Point(287, 182),
                AutoSize = true,
                Checked = true
            };
            this.Controls.Add(this.acrossPoses);
            this.Controls.Add(this.frameCounter);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.run);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.poseSeconds);
            this.Controls.Add(this.hweight);
            this.Controls.Add(this.cancel);
            this.Controls.Add(this.frameShower);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.Name = "FrameOptimizerDialog";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Sprite Sheet Ripper";
            ((System.ComponentModel.ISupportInitialize)(this.frameShower)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.PictureBox frameShower;
        private System.Windows.Forms.Button cancel;
        private System.Windows.Forms.ComboBox hweight;
        private System.Windows.Forms.ComboBox poseSeconds;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.CheckBox acrossPoses;
        private System.Windows.Forms.Button run;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label frameCounter;
    }
}
