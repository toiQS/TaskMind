// Application Layer/TaskMind.Application.Commons/Emails/EmailTemplate.cs
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace TaskMind.ApplicationLayer.Commons.Emails
{
    /// <summary>Email liên quan đến tài khoản (xác thực, đặt lại mật khẩu, kích hoạt...).</summary>
    public class EmailContent
    {
        public string Title { get; init; } = string.Empty;
        /// <summary>Nội dung HTML. Handler gọi chịu trách nhiệm HtmlEncode dữ liệu người dùng.</summary>
        public string BodyHtml { get; init; } = string.Empty;
        /// <summary>Mã xác thực (OTP) tùy chọn, hiển thị cỡ lớn.</summary>
        public string? Code { get; init; }
        public string? ActionUrl { get; init; }
        public string? ActionText { get; init; }
        /// <summary>Ghi chú cuối, ví dụ "Liên kết hết hạn sau 15 phút."</summary>
        public string? Note { get; init; }
    }

    public enum EmailTone { Info, Success, Warning, Danger }

    /// <summary>Email thông báo nghiệp vụ (công việc, dự án, nhắc hạn...). Mọi trường text được tự HtmlEncode, trừ BodyHtml.</summary>
    public class NotificationEmailContent : EmailContent
    {
        /// <summary>Dòng xem trước trong hộp thư đến.</summary>
        public string? Preheader { get; init; }
        /// <summary>Nhãn trạng thái, ví dụ "Sắp đến hạn".</summary>
        public string? Badge { get; init; }
        public EmailTone Tone { get; init; } = EmailTone.Info;
        public string? RecipientName { get; init; }
        /// <summary>Bảng chi tiết: (nhãn, giá trị).</summary>
        public IReadOnlyList<(string Label, string Value)> Details { get; init; } = Array.Empty<(string, string)>();
        /// <summary>Danh sách mục liên quan (công việc, hoạt động...).</summary>
        public IReadOnlyList<EmailListItem> Items { get; init; } = Array.Empty<EmailListItem>();
        public string? ItemsHeading { get; init; }
        public string? SecondaryUrl { get; init; }
        public string? SecondaryText { get; init; }
    }

    public record EmailListItem(string Title, string? Description = null, string? Meta = null);

    /// <summary>Layout email dùng chung cho toàn hệ thống TaskMind (mục 4.17).</summary>
    public static class EmailTemplate
    {
        /// <summary>Content-ID của logo đính kèm inline. Có thể thay bằng URL https công khai.</summary>
        public const string DefaultLogoSrc = "cid:taskmind-logo";

        private const string Font = "font-family:Segoe UI,Arial,sans-serif;";

        /// <summary>Email tài khoản: bố cục hẹp, căn giữa, một hành động.</summary>
        public static string Build(EmailContent content, string logoSrc = DefaultLogoSrc)
        {
            var rows = new StringBuilder();

            rows.Append($@"
<tr><td align=""center"" style=""padding:32px 32px 0;"">
  <img src=""{E(logoSrc)}"" width=""80"" height=""80"" alt=""TaskMind"" style=""display:block;border:0;"" />
</td></tr>
<tr><td align=""center"" style=""padding:20px 32px 0;{Font}"">
  <h1 style=""margin:0 0 12px;color:#111111;font-size:22px;"">{E(content.Title)}</h1>
  <div style=""color:#444444;font-size:14px;line-height:1.6;"">{content.BodyHtml}</div>
</td></tr>");

            if (!string.IsNullOrWhiteSpace(content.Code))
                rows.Append($@"
<tr><td align=""center"" style=""padding:20px 32px 0;"">
  <div style=""display:inline-block;border:2px dashed #111111;padding:14px 24px;font-family:Consolas,monospace;font-size:30px;font-weight:700;letter-spacing:8px;color:#111111;"">{E(content.Code)}</div>
</td></tr>");

            AppendButtons(rows, content.ActionUrl, content.ActionText, null, null, "center");
            AppendNote(rows, content.Note, "center");

            return Layout(content.Title, null, 480, rows.ToString());
        }

        /// <summary>Email thông báo: header thương hiệu, nhãn trạng thái, bảng chi tiết, danh sách, hai hành động.</summary>
        public static string BuildNotification(NotificationEmailContent content, string logoSrc = DefaultLogoSrc)
        {
            var (toneText, toneBack) = content.Tone switch
            {
                EmailTone.Success => ("#166534", "#DCFCE7"),
                EmailTone.Warning => ("#92400E", "#FEF3C7"),
                EmailTone.Danger => ("#991B1B", "#FEE2E2"),
                _ => ("#111111", "#EEEEEE")
            };

            var rows = new StringBuilder();

            rows.Append($@"
<tr><td style=""padding:16px 32px;border-bottom:4px solid #111111;"">
  <table role=""presentation"" cellpadding=""0"" cellspacing=""0""><tr>
    <td><img src=""{E(logoSrc)}"" width=""56"" height=""56"" alt="""" style=""display:block;border:0;"" /></td>
    <td style=""padding-left:12px;{Font}font-size:20px;font-weight:700;color:#111111;"">TaskMind</td>
  </tr></table>
</td></tr>
<tr><td style=""padding:28px 32px 0;{Font}"">");

            if (!string.IsNullOrWhiteSpace(content.Badge))
                rows.Append($@"
  <span style=""display:inline-block;background-color:{toneBack};color:{toneText};padding:4px 10px;border-radius:4px;font-size:12px;font-weight:600;"">{E(content.Badge)}</span>");

            rows.Append($@"
  <h1 style=""margin:12px 0 16px;color:#111111;font-size:22px;line-height:1.3;"">{E(content.Title)}</h1>
  <div style=""color:#444444;font-size:14px;line-height:1.6;"">");

            if (!string.IsNullOrWhiteSpace(content.RecipientName))
                rows.Append($@"<p style=""margin:0 0 8px;"">Chào {E(content.RecipientName)},</p>");

            rows.Append($"{content.BodyHtml}</div>\n</td></tr>");

            if (!string.IsNullOrWhiteSpace(content.Code))
                rows.Append($@"
<tr><td style=""padding:16px 32px 0;font-family:Consolas,monospace;font-size:24px;font-weight:700;letter-spacing:4px;"">{E(content.Code)}</td></tr>");

            if (content.Details.Count > 0)
            {
                rows.Append($@"
<tr><td style=""padding:20px 32px 0;"">
  <table width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""border-top:1px solid #DDDDDD;{Font}font-size:14px;"">");
                foreach (var (label, value) in content.Details)
                    rows.Append($@"
    <tr>
      <td width=""35%"" valign=""top"" style=""padding:10px 8px 10px 0;border-bottom:1px solid #DDDDDD;color:#777777;"">{E(label)}</td>
      <td valign=""top"" style=""padding:10px 0;border-bottom:1px solid #DDDDDD;color:#111111;font-weight:600;"">{E(value)}</td>
    </tr>");
                rows.Append("</table>\n</td></tr>");
            }

            if (content.Items.Count > 0)
            {
                rows.Append($@"
<tr><td style=""padding:24px 32px 0;{Font}"">");
                if (!string.IsNullOrWhiteSpace(content.ItemsHeading))
                    rows.Append($@"<h2 style=""margin:0 0 12px;font-size:16px;color:#111111;"">{E(content.ItemsHeading)}</h2>");
                foreach (var item in content.Items)
                {
                    rows.Append($@"
  <div style=""border-left:3px solid #111111;background-color:#F7F7F7;padding:10px 14px;margin-bottom:8px;"">
    <div style=""font-size:14px;font-weight:600;color:#111111;"">{E(item.Title)}</div>");
                    if (!string.IsNullOrWhiteSpace(item.Description))
                        rows.Append($@"<div style=""font-size:13px;color:#444444;"">{E(item.Description)}</div>");
                    if (!string.IsNullOrWhiteSpace(item.Meta))
                        rows.Append($@"<div style=""font-size:12px;color:#777777;"">{E(item.Meta)}</div>");
                    rows.Append("</div>");
                }
                rows.Append("</td></tr>");
            }

            AppendButtons(rows, content.ActionUrl, content.ActionText, content.SecondaryUrl, content.SecondaryText, "left");
            AppendNote(rows, content.Note, "left");

            return Layout(content.Title, content.Preheader, 600, rows.ToString());
        }

        private static void AppendButtons(StringBuilder rows, string? url, string? text,
            string? url2, string? text2, string align)
        {
            var html = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(url) && !string.IsNullOrWhiteSpace(text))
                html.Append($@"<a href=""{E(url)}"" style=""display:inline-block;background-color:#111111;color:#ffffff;border:2px solid #111111;padding:11px 26px;border-radius:4px;text-decoration:none;font-size:14px;font-weight:600;margin:0 8px 8px 0;"">{E(text)}</a>");

            if (!string.IsNullOrWhiteSpace(url2) && !string.IsNullOrWhiteSpace(text2))
                html.Append($@"<a href=""{E(url2)}"" style=""display:inline-block;color:#111111;border:2px solid #111111;padding:11px 26px;border-radius:4px;text-decoration:none;font-size:14px;font-weight:600;margin:0 0 8px;"">{E(text2)}</a>");

            if (html.Length > 0)
                rows.Append($@"
<tr><td align=""{align}"" style=""padding:24px 32px 0;{Font}"">{html}</td></tr>");
        }

        private static void AppendNote(StringBuilder rows, string? note, string align)
        {
            if (!string.IsNullOrWhiteSpace(note))
                rows.Append($@"
<tr><td align=""{align}"" style=""padding:16px 32px 0;{Font}font-size:12px;color:#777777;"">{E(note)}</td></tr>");
        }

        private static string Layout(string title, string? preheader, int width, string rows)
        {
            var preview = string.IsNullOrWhiteSpace(preheader)
                ? string.Empty
                : $@"<div style=""display:none;max-height:0;overflow:hidden;mso-hide:all;"">{E(preheader)}</div>";

            return $@"<!DOCTYPE html>
<html lang=""vi"">
<head>
<meta charset=""utf-8"" />
<meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
<title>{E(title)}</title>
</head>
<body style=""margin:0;padding:0;background-color:#EFEFEF;"">
{preview}
<table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#EFEFEF;"">
<tr><td align=""center"" style=""padding:32px 12px;"">
  <table role=""presentation"" width=""{width}"" cellpadding=""0"" cellspacing=""0"" style=""width:100%;max-width:{width}px;background-color:#ffffff;"">
{rows}
<tr><td style=""padding:28px 0 0;""></td></tr>
<tr><td align=""center"" style=""padding:18px 32px;background-color:#111111;{Font}font-size:12px;line-height:1.6;color:#BBBBBB;"">
  Đây là email tự động từ hệ thống TaskMind, vui lòng không trả lời email này.<br />
  &copy; {DateTime.UtcNow.Year} TaskMind. All rights reserved.
</td></tr>
  </table>
</td></tr>
</table>
</body>
</html>";
        }

        private static string E(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
    }
}