namespace SMWControlibControls.GraphicsControls
{
    partial class ResizeableSpriteGridController
    {
        /// <summary> 
        /// Variable del diseñador necesaria.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Limpiar los recursos que se estén usando.
        /// </summary>
        /// <param name="disposing">true si los recursos administrados se deben desechar; false en caso contrario.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Código generado por el Diseñador de componentes

        /// <summary> 
        /// Método necesario para admitir el Diseñador. No se puede modificar
        /// el contenido de este método con el editor de código.
        /// </summary>
        private void InitializeComponent()
        {
            section1 = new System.Windows.Forms.Panel();
            spriteGridController1 = new SpriteGridController();
            down = new System.Windows.Forms.Panel();
            up = new System.Windows.Forms.Panel();
            right = new System.Windows.Forms.Panel();
            left = new System.Windows.Forms.Panel();
            section1.SuspendLayout();
            SuspendLayout();
            // 
            // section1
            // 
            section1.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            section1.Controls.Add(spriteGridController1);
            section1.Controls.Add(down);
            section1.Controls.Add(up);
            section1.Controls.Add(right);
            section1.Controls.Add(left);
            section1.Dock = System.Windows.Forms.DockStyle.Fill;
            section1.Location = new System.Drawing.Point(0, 0);
            section1.Margin = new System.Windows.Forms.Padding(4);
            section1.Name = "section1";
            section1.Size = new System.Drawing.Size(898, 856);
            section1.TabIndex = 1;
            // 
            // spriteGridController1
            // 
            spriteGridController1.Dock = System.Windows.Forms.DockStyle.Fill;
            spriteGridController1.Font = new System.Drawing.Font("Lucida Console", 8.25F, System.Drawing.FontStyle.Bold);
            spriteGridController1.Location = new System.Drawing.Point(0, 0);
            spriteGridController1.Margin = new System.Windows.Forms.Padding(0);
            spriteGridController1.MaximumSize = new System.Drawing.Size(810, 881);
            spriteGridController1.MidX = -128;
            spriteGridController1.MidY = 120;
            spriteGridController1.MinimumSize = new System.Drawing.Size(658, 180);
            spriteGridController1.Name = "spriteGridController1";
            spriteGridController1.Size = new System.Drawing.Size(810, 852);
            spriteGridController1.TabIndex = 4;
            // 
            // down
            // 
            down.Dock = System.Windows.Forms.DockStyle.Bottom;
            down.Location = new System.Drawing.Point(0, 852);
            down.Margin = new System.Windows.Forms.Padding(4);
            down.Name = "down";
            down.Size = new System.Drawing.Size(894, 0);
            down.TabIndex = 3;
            // 
            // up
            // 
            up.Dock = System.Windows.Forms.DockStyle.Top;
            up.Location = new System.Drawing.Point(0, 0);
            up.Margin = new System.Windows.Forms.Padding(4);
            up.Name = "up";
            up.Size = new System.Drawing.Size(894, 0);
            up.TabIndex = 2;
            // 
            // right
            // 
            right.Dock = System.Windows.Forms.DockStyle.Right;
            right.Location = new System.Drawing.Point(894, 0);
            right.Margin = new System.Windows.Forms.Padding(4);
            right.Name = "right";
            right.Size = new System.Drawing.Size(0, 852);
            right.TabIndex = 1;
            // 
            // left
            // 
            left.Dock = System.Windows.Forms.DockStyle.Left;
            left.Location = new System.Drawing.Point(0, 0);
            left.Margin = new System.Windows.Forms.Padding(4);
            left.Name = "left";
            left.Size = new System.Drawing.Size(0, 852);
            left.TabIndex = 0;
            // 
            // ResizeableSpriteGridController
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(144F, 144F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            Controls.Add(section1);
            Margin = new System.Windows.Forms.Padding(4);
            Name = "ResizeableSpriteGridController";
            Size = new System.Drawing.Size(898, 856);
            section1.ResumeLayout(false);
            ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel section1;
        private SpriteGridController spriteGridController1;
        private System.Windows.Forms.Panel down;
        private System.Windows.Forms.Panel up;
        private System.Windows.Forms.Panel right;
        private System.Windows.Forms.Panel left;
    }
}
