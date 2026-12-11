using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static System.Tests.UiKit;

namespace System.Tests;

public abstract class StBase : BaseSystemTest
{
    protected static bool Realtime;
    protected static Task GoAsync(IPage p, string url) => Realtime ? p.GotoAsync(url.StartsWith('/') ? url : "/" + url) : GotoAndWaitAsync(p, url);
    protected override bool BlockRealtime => !Realtime;

    protected async Task<IPage> AsAsync(string role, string url = "/")
    {
        for (var attempt = 0; ; attempt++)
        {
            var page = await NewPageAsRoleAsync(role);
            page.SetDefaultTimeout(15000);
            page.SetDefaultNavigationTimeout(30000);
            try { await GoAsync(page, url); }
            catch (TimeoutException) when (attempt == 0) { InvalidateRole(role); continue; }
            if (PathOf(page) == "/login" && attempt == 0) { InvalidateRole(role); continue; }
            return page;
        }
    }

    protected static ILocator Modal(IPage page, string title) => page.GetByRole(AriaRole.Dialog).Filter(new() { HasText = title }).Last;
    protected static ILocator Btn(IPage page, string text) => text.Contains('/') ? page.GetByRole(AriaRole.Button, new() { Name = text }) : page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex(Regex.Escape(text) + "$") });
    protected static ILocator Btn(ILocator scope, string text) => text.Contains('/') ? scope.GetByRole(AriaRole.Button, new() { Name = text }) : scope.GetByRole(AriaRole.Button, new() { NameRegex = new Regex(Regex.Escape(text) + "$") });
    protected static ILocator SelectBox(IPage page, string text) => page.Locator(".ant-select").Filter(new() { HasText = text }).First;
    protected static ILocator FormCombo(ILocator scope, string label) =>
        scope.Locator(".ant-form-item").Filter(new() { HasText = label }).GetByRole(AriaRole.Combobox).First;
    protected static Task ConfirmDlg(IPage page) => page.Locator(".ant-modal-confirm-btns").GetByRole(AriaRole.Button).Last.ClickAsync();
    /// <summary>Hộp xác nhận (vd "Xác nhận số tiền") hiện sau khi bấm Lưu: bấm Xác nhận nếu có; không có thì bỏ qua.</summary>
    protected static async Task ConfirmModalIfAskedAsync(IPage page)
    {
        var ok = page.Locator(".ant-modal-confirm-btns:visible").GetByRole(AriaRole.Button).Last;
        try { await ok.ClickAsync(new() { Timeout = 3000 }); }
        catch (TimeoutException) { }
    }

    protected static ILocator RowOf(IPage page, string text) => page.GetByRole(AriaRole.Row).Filter(new() { HasText = text }).First;

    protected static async Task PickAsync(IPage page, ILocator select, string text)
    {
        try { await select.ClickAsync(new() { Timeout = 3000 }); }
        catch (TimeoutException) { await select.FocusAsync(); await select.PressAsync("ArrowDown"); }
        await Options(page).Filter(new() { HasText = text }).First.ClickAsync();
    }

    protected static async Task TypeAsync(ILocator input, string value)
    {
        await input.ClickAsync();
        await input.PressAsync("Control+a");
        await input.PressAsync("Delete");
        if (value.Length > 0) await input.PressSequentiallyAsync(value);
        await input.PressAsync("Tab");
    }

    protected static readonly FilePayload Png = new()
    {
        Name = "st_auto.png", MimeType = "image/png",
        Buffer = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="),
    };
}
