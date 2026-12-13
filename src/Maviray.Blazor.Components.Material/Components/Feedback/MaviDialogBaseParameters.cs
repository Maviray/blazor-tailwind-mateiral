using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Material.Components.Feedback;

public class MaviDialogBaseParameters
{
    public string? Title { get; set; }
    public ThemeColorScheme ThemeColorScheme { get; set; }
    public ZIndex ZIndex { get; set; } = ZIndex.Forty;
    public BackdropOpacity BackdropOpacity { get; set; } = BackdropOpacity.Lighten;
    public ComponentRelativePosition ComponentRelativePosition { get; set; } = ComponentRelativePosition.Center;
    public ElementSize ProgressSize { get; set; }

    /// <summary>
    ///     Closes the dialog when the user clicks the backdrop, as the Close button does (and, as Escape does, not while
    ///     the dialog is busy). A click counts when both the press and the release land on the backdrop: the area around
    ///     the dialog box, whatever the position. A press inside the box that is released on the backdrop, such as a text
    ///     selection that overshoots the box, doesn't close the dialog. Off by default.
    /// </summary>
    public bool CloseOnBackdropClick { get; set; }
    public bool CloseOnUserAction { get; set; } = true;

    public bool DisplayConfirmButton { get; set; } = true;
    public bool DisplayCancelButton { get; set; } = true;
    public bool DisplayCloseButton { get; set; } = true;
    public bool HideOverflow { get; set; }

    public string? ConfirmButtonTitle { get; set; } = "Confirm";
    public string? CancelButtonTitle { get; set; } = "Cancel";
    public string? CloseButtonTitle { get; set; } = "Close";

    public string? Width { get; set; } = "w-full";
    public string? BackgroundColor { get; set; } = "bg-white";
    public string? DialogBoxCss { get; set; }
    public string? ContainerOverrideCss { get; set; }

    public void Update(MaviDialogBaseParameters parameters)
    {
        Title = parameters.Title;
        ThemeColorScheme = parameters.ThemeColorScheme;
        ZIndex = parameters.ZIndex;
        BackdropOpacity = parameters.BackdropOpacity;
        ComponentRelativePosition = parameters.ComponentRelativePosition;

        CloseOnBackdropClick = parameters.CloseOnBackdropClick;
        CloseOnUserAction = parameters.CloseOnUserAction;

        DisplayConfirmButton = parameters.DisplayConfirmButton;
        DisplayCancelButton = parameters.DisplayCancelButton;
        DisplayCloseButton = parameters.DisplayCloseButton;

        ConfirmButtonTitle = parameters.ConfirmButtonTitle;
        CancelButtonTitle = parameters.CancelButtonTitle;
        CloseButtonTitle = parameters.CloseButtonTitle;

        Width = parameters.Width;
        BackgroundColor = parameters.BackgroundColor;
        ProgressSize = parameters.ProgressSize;
        DialogBoxCss = parameters.DialogBoxCss;
    }

    public MaviDialogBaseParameters SetTitle(string? title)
    {
        Title = title;
        return this;
    }

    public MaviDialogBaseParameters SetModalCss(string? modalCss)
    {
        DialogBoxCss = modalCss;
        return this;
    }

    public MaviDialogBaseParameters SetWidth(string? width)
    {
        Width = width;
        return this;
    }

    public MaviDialogBaseParameters SetBackgroundColor(string? backgroundColor)
    {
        BackgroundColor = backgroundColor;
        return this;
    }
}