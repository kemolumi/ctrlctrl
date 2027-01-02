using DependencyPropertyGenerator;
using System.Collections;
using System.Windows.Controls;
using System.Windows.Markup;

namespace Desktop.Controls
{
    [ContentProperty(nameof(Body))]
    [DependencyProperty<object>("Body")]

    [DependencyProperty<bool>("IsOpen", DefaultValue = false)]
    [DependencyProperty<double>("CornerRadius", DefaultValue = 4)]
    [DependencyProperty<Dock>("From", DefaultValue = Dock.Left)]
    [DependencyProperty<double>("ExtraX", DefaultValue = 0)]

    [DependencyProperty<double>("X", IsReadOnly = true)]
    public partial class EditorSettingFlyIn : UserControl
    {
        public EditorSettingFlyIn()
        {
            InitializeComponent();
        }

        [RelayCommand]
        private void LoadX() => OnIsOpenChanged();

        partial void OnIsOpenChanged() => X = IsOpen ? 0 : (-ActualWidth - ExtraX) * (From == Dock.Left ? 1 : -1);

        partial void OnBodyChanged(object? oldValue, object? newValue)
        {
            RemoveLogicalChild(oldValue);
            AddLogicalChild(newValue);
        }

        protected override IEnumerator LogicalChildren
        {
            get
            {
                var children = base.LogicalChildren;
                while (children?.MoveNext() == true)
                    yield return children.Current;

                if (Body is not null)
                    yield return Body;
            }
        }
    }
}
