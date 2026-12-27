using DependencyPropertyGenerator;
using System.Windows.Controls;
using System.Windows.Markup;

namespace Desktop.Controls
{
    [ContentProperty(nameof(Body))]
    [DependencyProperty<object>("Body")]

    [DependencyProperty<bool>("IsOpen", DefaultValue = false)]
    [DependencyProperty<double>("CornerRadius", DefaultValue = 4)]
    [DependencyProperty<double>("ExtraX", DefaultValue = 0)]

    [DependencyProperty<double>("X", IsReadOnly = true)]
    [DependencyProperty<double>("Y", IsReadOnly = true)]
    public partial class EditorSettingFlyIn : UserControl
    {
        public EditorSettingFlyIn()
        {
            InitializeComponent();
        }

        [RelayCommand]
        private void LoadX() => OnIsOpenChanged();

        partial void OnIsOpenChanged() => X = IsOpen ? 0 : -ActualWidth - ExtraX;
    }
}
