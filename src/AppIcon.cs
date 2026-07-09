using System.Drawing;
using System.Windows.Forms;

public static class AppIcon
{
    public static Icon Load()
    {
        try
        {
            Icon? extracted = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (extracted != null)
                return (Icon)extracted.Clone();
        }
        catch
        {
            // Fall back to a standard Windows icon if extraction fails.
        }

        return (Icon)SystemIcons.Application.Clone();
    }
}
