// =====================================================================================
//  frmLicencia - Activación de la licencia BIM_ROMS (se muestra si no hay licencia válida)
//  La clave se escribe oculta (••••) y no se puede copiar del cuadro.
// =====================================================================================
using System;
using System.Drawing;
using System.Windows.Forms;
using VialPeru.Plugin.Core;

namespace VialPeru.Plugin.UI
{
    public sealed class frmLicencia : Form
    {
        private readonly TextBox txtClave = new TextBox { Width = 300, Font = new Font("Consolas", 11f), UseSystemPasswordChar = true, ShortcutsEnabled = false };
        private readonly Label lblEstado = new Label { AutoSize = false, Width = 420, Height = 40 };

        public frmLicencia(string motivo)
        {
            Text = "BIM_ROMS - Activar licencia";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(460, 330);
            BackColor = Color.White;
            Font = Tema.Fuente;

            var cab = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Tema.Barra };
            cab.Paint += (s, e) =>
            {
                using var f1 = new Font("Segoe UI", 15f, FontStyle.Bold);
                TextRenderer.DrawText(e.Graphics, "BIM_ROMS", f1, new Point(16, 8), Color.White);
                TextRenderer.DrawText(e.Graphics, Licencia.Empresa + " · " + Licencia.Autor, Tema.Fuente, new Point(18, 38), Color.FromArgb(191, 219, 254));
            };

            var cuerpo = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(18, 12, 18, 12), WrapContents = false };
            cuerpo.Controls.Add(new Label { Text = motivo, AutoSize = false, Width = 420, Height = 36, ForeColor = Tema.Peligro, Font = Tema.FuenteNegrita });
            cuerpo.Controls.Add(new Label { Text = "Clave de licencia:", AutoSize = true, Font = Tema.FuenteNegrita });
            cuerpo.Controls.Add(txtClave);
            cuerpo.Controls.Add(new Label { Text = "Código de este equipo: " + Licencia.Equipo, AutoSize = true, ForeColor = Tema.TextoSuave });
            var botones = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 10, 0, 6) };
            var btnActivar = new Button { Text = "Activar", AutoSize = true };
            var btnCerrar = new Button { Text = "Cerrar", AutoSize = true, DialogResult = DialogResult.Cancel };
            Tema.EstilizarBoton(btnActivar, Tema.Modulos[2].Acento);
            Tema.EstilizarBoton(btnCerrar, Color.FromArgb(71, 85, 105));
            botones.Controls.AddRange(new Control[] { btnActivar, btnCerrar });
            cuerpo.Controls.Add(botones);
            cuerpo.Controls.Add(lblEstado);
            cuerpo.Controls.Add(new Label
            {
                Text = $"Para adquirir o renovar su licencia:\nWhatsApp {Licencia.WhatsApp}  ·  {Licencia.Correo}",
                AutoSize = true, ForeColor = Tema.TextoSuave
            });

            Controls.Add(cuerpo);
            Controls.Add(cab);
            AcceptButton = btnActivar;
            CancelButton = btnCerrar;

            btnActivar.Click += (s, e) =>
            {
                var r = Licencia.Activar(txtClave.Text);
                if (!r.Valida) { txtClave.SelectAll(); txtClave.Focus(); }
                lblEstado.ForeColor = r.Valida ? Tema.Exito : Tema.Peligro;
                lblEstado.Text = r.Mensaje;
                if (r.Valida)
                {
                    MessageBox.Show(this, r.Mensaje, "BIM_ROMS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    txtClave.Clear();
                    DialogResult = DialogResult.OK;
                    Close();
                }
            };
        }
    }
}
