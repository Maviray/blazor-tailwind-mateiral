using Maviray.Blazor.Components.Core.Enums;

namespace Maviray.Blazor.Components.Material.Constants;

/// <summary>Maps each <see cref="ThemeColorScheme" /> to its role classes. Every class is written out so Tailwind generates it.</summary>
internal static class ThemeRoleClasses
{
    public static ThemeRoleClassSet For(ThemeColorScheme scheme)
    {
        return scheme switch
        {
            ThemeColorScheme.Default => new ThemeRoleClassSet
            {
                RoleName = "default",
                Fill = "bg-(--theme-default-fill)",
                FillBorder = "border-(--theme-default-fill)",
                FillHover = "hover:bg-(--theme-default-fill-hover)",
                OnFill = "text-(--theme-on-default)",
                MarkBg = "bg-(--theme-on-default)",
                MarkText = "text-(--theme-on-default)",
                Text = "text-(--theme-default-text)",
                Stroke = "stroke-(--theme-default-text)",
                TextBg = "bg-(--theme-default-text)",
                Border = "border-(--theme-default-text)",
                Tonal = "bg-(--theme-default-tonal)",
                TonalBorder = "border-(--theme-default-tonal)",
                TonalDivide = "divide-(--theme-default-tonal)",
                TonalHover = "hover:bg-(--theme-default-tonal)",
                OnTonal = "text-(--theme-on-default-tonal)"
            },
            ThemeColorScheme.Primary => new ThemeRoleClassSet
            {
                RoleName = "primary",
                Fill = "bg-(--theme-primary-fill)",
                FillBorder = "border-(--theme-primary-fill)",
                FillHover = "hover:bg-(--theme-primary-fill-hover)",
                OnFill = "text-(--theme-on-primary)",
                MarkBg = "bg-(--theme-on-primary)",
                MarkText = "text-(--theme-on-primary)",
                Text = "text-(--theme-primary-text)",
                Stroke = "stroke-(--theme-primary-text)",
                TextBg = "bg-(--theme-primary-text)",
                Border = "border-(--theme-primary-text)",
                Tonal = "bg-(--theme-primary-tonal)",
                TonalBorder = "border-(--theme-primary-tonal)",
                TonalDivide = "divide-(--theme-primary-tonal)",
                TonalHover = "hover:bg-(--theme-primary-tonal)",
                OnTonal = "text-(--theme-on-primary-tonal)"
            },
            ThemeColorScheme.Secondary => new ThemeRoleClassSet
            {
                RoleName = "secondary",
                Fill = "bg-(--theme-secondary-fill)",
                FillBorder = "border-(--theme-secondary-fill)",
                FillHover = "hover:bg-(--theme-secondary-fill-hover)",
                OnFill = "text-(--theme-on-secondary)",
                MarkBg = "bg-(--theme-on-secondary)",
                MarkText = "text-(--theme-on-secondary)",
                Text = "text-(--theme-secondary-text)",
                Stroke = "stroke-(--theme-secondary-text)",
                TextBg = "bg-(--theme-secondary-text)",
                Border = "border-(--theme-secondary-text)",
                Tonal = "bg-(--theme-secondary-tonal)",
                TonalBorder = "border-(--theme-secondary-tonal)",
                TonalDivide = "divide-(--theme-secondary-tonal)",
                TonalHover = "hover:bg-(--theme-secondary-tonal)",
                OnTonal = "text-(--theme-on-secondary-tonal)"
            },
            ThemeColorScheme.Tertiary => new ThemeRoleClassSet
            {
                RoleName = "tertiary",
                Fill = "bg-(--theme-tertiary-fill)",
                FillBorder = "border-(--theme-tertiary-fill)",
                FillHover = "hover:bg-(--theme-tertiary-fill-hover)",
                OnFill = "text-(--theme-on-tertiary)",
                MarkBg = "bg-(--theme-on-tertiary)",
                MarkText = "text-(--theme-on-tertiary)",
                Text = "text-(--theme-tertiary-text)",
                Stroke = "stroke-(--theme-tertiary-text)",
                TextBg = "bg-(--theme-tertiary-text)",
                Border = "border-(--theme-tertiary-text)",
                Tonal = "bg-(--theme-tertiary-tonal)",
                TonalBorder = "border-(--theme-tertiary-tonal)",
                TonalDivide = "divide-(--theme-tertiary-tonal)",
                TonalHover = "hover:bg-(--theme-tertiary-tonal)",
                OnTonal = "text-(--theme-on-tertiary-tonal)"
            },
            ThemeColorScheme.Accent => new ThemeRoleClassSet
            {
                RoleName = "accent",
                Fill = "bg-(--theme-accent-fill)",
                FillBorder = "border-(--theme-accent-fill)",
                FillHover = "hover:bg-(--theme-accent-fill-hover)",
                OnFill = "text-(--theme-on-accent)",
                MarkBg = "bg-(--theme-dark-seven)",
                MarkText = "text-(--theme-dark-seven)",
                Text = "text-(--theme-accent-text)",
                Stroke = "stroke-(--theme-accent-text)",
                TextBg = "bg-(--theme-accent-text)",
                Border = "border-(--theme-accent-text)",
                Tonal = "bg-(--theme-accent-tonal)",
                TonalBorder = "border-(--theme-accent-tonal)",
                TonalDivide = "divide-(--theme-accent-tonal)",
                TonalHover = "hover:bg-(--theme-accent-tonal)",
                OnTonal = "text-(--theme-on-accent-tonal)"
            },
            ThemeColorScheme.Highlight => new ThemeRoleClassSet
            {
                RoleName = "highlight",
                Fill = "bg-(--theme-highlight-fill)",
                FillBorder = "border-(--theme-highlight-fill)",
                FillHover = "hover:bg-(--theme-highlight-fill-hover)",
                OnFill = "text-(--theme-on-highlight)",
                MarkBg = "bg-(--theme-on-highlight)",
                MarkText = "text-(--theme-on-highlight)",
                Text = "text-(--theme-highlight-text)",
                Stroke = "stroke-(--theme-highlight-text)",
                TextBg = "bg-(--theme-highlight-text)",
                Border = "border-(--theme-highlight-text)",
                Tonal = "bg-(--theme-highlight-tonal)",
                TonalBorder = "border-(--theme-highlight-tonal)",
                TonalDivide = "divide-(--theme-highlight-tonal)",
                TonalHover = "hover:bg-(--theme-highlight-tonal)",
                OnTonal = "text-(--theme-on-highlight-tonal)"
            },
            ThemeColorScheme.Success => new ThemeRoleClassSet
            {
                RoleName = "success",
                Fill = "bg-(--theme-success-fill)",
                FillBorder = "border-(--theme-success-fill)",
                FillHover = "hover:bg-(--theme-success-fill-hover)",
                OnFill = "text-(--theme-on-success)",
                MarkBg = "bg-(--theme-on-success)",
                MarkText = "text-(--theme-on-success)",
                Text = "text-(--theme-success-text)",
                Stroke = "stroke-(--theme-success-text)",
                TextBg = "bg-(--theme-success-text)",
                Border = "border-(--theme-success-text)",
                Tonal = "bg-(--theme-success-tonal)",
                TonalBorder = "border-(--theme-success-tonal)",
                TonalDivide = "divide-(--theme-success-tonal)",
                TonalHover = "hover:bg-(--theme-success-tonal)",
                OnTonal = "text-(--theme-on-success-tonal)"
            },
            ThemeColorScheme.Info => new ThemeRoleClassSet
            {
                RoleName = "info",
                Fill = "bg-(--theme-info-fill)",
                FillBorder = "border-(--theme-info-fill)",
                FillHover = "hover:bg-(--theme-info-fill-hover)",
                OnFill = "text-(--theme-on-info)",
                MarkBg = "bg-(--theme-on-info)",
                MarkText = "text-(--theme-on-info)",
                Text = "text-(--theme-info-text)",
                Stroke = "stroke-(--theme-info-text)",
                TextBg = "bg-(--theme-info-text)",
                Border = "border-(--theme-info-text)",
                Tonal = "bg-(--theme-info-tonal)",
                TonalBorder = "border-(--theme-info-tonal)",
                TonalDivide = "divide-(--theme-info-tonal)",
                TonalHover = "hover:bg-(--theme-info-tonal)",
                OnTonal = "text-(--theme-on-info-tonal)"
            },
            ThemeColorScheme.Warning => new ThemeRoleClassSet
            {
                RoleName = "warning",
                Fill = "bg-(--theme-warning-fill)",
                FillBorder = "border-(--theme-warning-fill)",
                FillHover = "hover:bg-(--theme-warning-fill-hover)",
                OnFill = "text-(--theme-on-warning)",
                MarkBg = "bg-(--theme-dark-seven)",
                MarkText = "text-(--theme-dark-seven)",
                Text = "text-(--theme-warning-text)",
                Stroke = "stroke-(--theme-warning-text)",
                TextBg = "bg-(--theme-warning-text)",
                Border = "border-(--theme-warning-text)",
                Tonal = "bg-(--theme-warning-tonal)",
                TonalBorder = "border-(--theme-warning-tonal)",
                TonalDivide = "divide-(--theme-warning-tonal)",
                TonalHover = "hover:bg-(--theme-warning-tonal)",
                OnTonal = "text-(--theme-on-warning-tonal)"
            },
            ThemeColorScheme.Alert => new ThemeRoleClassSet
            {
                RoleName = "alert",
                Fill = "bg-(--theme-alert-fill)",
                FillBorder = "border-(--theme-alert-fill)",
                FillHover = "hover:bg-(--theme-alert-fill-hover)",
                OnFill = "text-(--theme-on-alert)",
                MarkBg = "bg-(--theme-on-alert)",
                MarkText = "text-(--theme-on-alert)",
                Text = "text-(--theme-alert-text)",
                Stroke = "stroke-(--theme-alert-text)",
                TextBg = "bg-(--theme-alert-text)",
                Border = "border-(--theme-alert-text)",
                Tonal = "bg-(--theme-alert-tonal)",
                TonalBorder = "border-(--theme-alert-tonal)",
                TonalDivide = "divide-(--theme-alert-tonal)",
                TonalHover = "hover:bg-(--theme-alert-tonal)",
                OnTonal = "text-(--theme-on-alert-tonal)"
            },
            ThemeColorScheme.Light => new ThemeRoleClassSet
            {
                RoleName = "light",
                Fill = "bg-(--theme-light-fill)",
                FillBorder = "border-(--theme-light-fill)",
                FillHover = "hover:bg-(--theme-light-fill-hover)",
                OnFill = "text-(--theme-on-light)",
                MarkBg = "bg-(--theme-dark-seven)",
                MarkText = "text-(--theme-dark-seven)",
                Text = "text-(--theme-light-text)",
                Stroke = "stroke-(--theme-light-text)",
                TextBg = "bg-(--theme-light-text)",
                Border = "border-(--theme-light-text)",
                Tonal = "bg-(--theme-light-tonal)",
                TonalBorder = "border-(--theme-light-tonal)",
                TonalDivide = "divide-(--theme-light-tonal)",
                TonalHover = "hover:bg-(--theme-light-tonal)",
                OnTonal = "text-(--theme-on-light-tonal)"
            },
            ThemeColorScheme.Dark => new ThemeRoleClassSet
            {
                RoleName = "dark",
                Fill = "bg-(--theme-dark-fill)",
                FillBorder = "border-(--theme-dark-fill)",
                FillHover = "hover:bg-(--theme-dark-fill-hover)",
                OnFill = "text-(--theme-on-dark)",
                MarkBg = "bg-(--theme-on-dark)",
                MarkText = "text-(--theme-on-dark)",
                Text = "text-(--theme-dark-text)",
                Stroke = "stroke-(--theme-dark-text)",
                TextBg = "bg-(--theme-dark-text)",
                Border = "border-(--theme-dark-text)",
                Tonal = "bg-(--theme-dark-tonal)",
                TonalBorder = "border-(--theme-dark-tonal)",
                TonalDivide = "divide-(--theme-dark-tonal)",
                TonalHover = "hover:bg-(--theme-dark-tonal)",
                OnTonal = "text-(--theme-on-dark-tonal)"
            },
            _ => throw new ArgumentOutOfRangeException(nameof(scheme), scheme, "Unknown theme color scheme.")
        };
    }
}
