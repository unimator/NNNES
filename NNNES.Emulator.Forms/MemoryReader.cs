using NNNES.Emulator.Proxy;
using System.ComponentModel;
using System.Globalization;

namespace NNNES.Emulator.Forms
{
    public partial class MemoryReader : UserControl
    {
        private Nes _nes;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Nes Nes
        {
            get => _nes;
            set
            {
                _nes = value;
            }
        }

        public MemoryReader()
        {
            InitializeComponent();
        }

        public void UpdateState()
        {
            if (!uint.TryParse(tbAddress.Text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var address))
            {
                return;
            }

            var value = _nes.ReadByte(address);
            lblValue.Text = value.ToString();
        }

        private void tbAddress_TextChanged(object sender, EventArgs e)
        {
            UpdateState();
        }
    }
}
