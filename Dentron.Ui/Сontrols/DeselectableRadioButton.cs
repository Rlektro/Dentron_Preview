using System.Windows.Controls;
namespace Dentron.Ui
{
    public class DeselectableRadioButton : RadioButton
    {
        protected override void OnToggle()
        {
            SetCurrentValue(IsCheckedProperty, IsChecked != true);
        }
    }

}
