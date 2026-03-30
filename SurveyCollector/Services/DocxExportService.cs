using System.IO;
using NPOI.XWPF.UserModel;
using SurveyCollector.Models;

namespace SurveyCollector.Services;

public class DocxExportService
{
    public async Task ExportAsync(SurveyProject project, string outputPath)
    {
        await Task.Run(() =>
        {
            using var doc = new XWPFDocument();

            // I. 조사 개요
            AddHeading(doc, "I. 조사 개요", 1);
            AddParagraph(doc, $"1. 조사명: {project.ProjectName}");
            AddParagraph(doc, $"2. 조사지역: {project.Address}");
            if (!string.IsNullOrEmpty(project.AreaSize))
                AddParagraph(doc, $"3. 조사면적: {project.AreaSize}");
            if (!string.IsNullOrEmpty(project.ClientName))
                AddParagraph(doc, $"4. 조사의뢰기관: {project.ClientName}");
            if (project.Latitude.HasValue && project.Longitude.HasValue)
                AddParagraph(doc, $"5. 좌표: 위도 {project.Latitude:F6}, 경도 {project.Longitude:F6}");

            // II. 조사대상지역 주변환경
            AddHeading(doc, "II. 조사대상지역 주변환경", 1);

            // 1. 자연·지리 환경
            AddHeading(doc, "1. 자연·지리 환경", 2);
            foreach (var geo in project.GeographicEnvironments.OrderBy(g => g.Category))
            {
                AddHeading(doc, $"({geo.Category})", 3);
                AddParagraph(doc, geo.Content);
                AddCaption(doc, $"출처: {geo.Source}");
            }

            // 2. 역사·고고 환경
            AddHeading(doc, "2. 역사·고고 환경", 2);
            foreach (var hist in project.HistoricalEnvironments)
            {
                AddHeading(doc, $"({hist.Section})", 3);
                AddParagraph(doc, hist.Content);
                AddCaption(doc, $"출처: {hist.Source}");
            }

            // III. 조사 내용
            AddHeading(doc, "III. 조사 내용", 1);

            // 1. 문헌조사
            AddHeading(doc, "1. 문헌조사", 2);

            // 1) 주변 문화재 현황
            AddHeading(doc, "1) 조사대상지역 주변 문화재 현황", 3);
            var heritages = project.CulturalHeritages
                .OrderBy(h => h.DistanceM).ToList();

            if (heritages.Count > 0)
            {
                AddParagraph(doc,
                    $"조사지역 경계로부터 {project.SearchRadius}m 이내에서 " +
                    $"문화재 {heritages.Count}개소가 확인되었다.");

                var table = doc.CreateTable(heritages.Count + 1, 6);
                // 헤더
                SetCell(table, 0, 0, "순번");
                SetCell(table, 0, 1, "유적명");
                SetCell(table, 0, 2, "소재지");
                SetCell(table, 0, 3, "시대");
                SetCell(table, 0, 4, "이격거리(m)");
                SetCell(table, 0, 5, "비고");

                for (int i = 0; i < heritages.Count; i++)
                {
                    var h = heritages[i];
                    SetCell(table, i + 1, 0, (i + 1).ToString());
                    SetCell(table, i + 1, 1, h.Name);
                    SetCell(table, i + 1, 2, h.Location);
                    SetCell(table, i + 1, 3, h.Era);
                    SetCell(table, i + 1, 4, h.DistanceM.ToString());
                    SetCell(table, i + 1, 5, h.Category);
                }
            }
            else
            {
                AddParagraph(doc, "조사지역 주변에서 문화재는 확인되지 않았다.");
            }

            // 2) 지명유래
            AddHeading(doc, "2) 조사대상지역 지명유래", 3);
            foreach (var pn in project.PlaceNameOrigins)
            {
                AddParagraph(doc, $"■ {pn.PlaceName}");
                AddParagraph(doc, pn.Origin);
                AddCaption(doc, $"출처: {pn.Source}");
            }

            // 기존 조사이력
            if (project.PreviousSurveys.Count > 0)
            {
                AddHeading(doc, "2. 기존 조사 이력", 2);
                foreach (var s in project.PreviousSurveys)
                {
                    AddParagraph(doc, $"- {s.ReportName} ({s.SurveyYear}, {s.Institution})");
                    if (!string.IsNullOrEmpty(s.Summary))
                        AddParagraph(doc, $"  결과: {s.Summary}");
                }
            }

            // GIS 수동입력 데이터
            foreach (var mi in project.ManualInputs)
            {
                AddHeading(doc, $"[수동입력] {mi.Section}", 3);
                AddParagraph(doc, mi.Content);
            }

            // 파일 저장
            using var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write);
            doc.Write(fs);
        });
    }

    private static void AddHeading(XWPFDocument doc, string text, int level)
    {
        var para = doc.CreateParagraph();
        para.Style = level switch
        {
            1 => "Heading1",
            2 => "Heading2",
            3 => "Heading3",
            _ => "Heading1"
        };
        var run = para.CreateRun();
        run.SetText(text);
        run.IsBold = true;
        run.FontSize = level switch { 1 => 16, 2 => 14, 3 => 12, _ => 16 };
        run.FontFamily = "맑은 고딕";
    }

    private static void AddParagraph(XWPFDocument doc, string text)
    {
        var para = doc.CreateParagraph();
        var run = para.CreateRun();
        run.SetText(text);
        run.FontSize = 11;
        run.FontFamily = "맑은 고딕";
    }

    private static void AddCaption(XWPFDocument doc, string text)
    {
        var para = doc.CreateParagraph();
        var run = para.CreateRun();
        run.SetText(text);
        run.FontSize = 9;
        run.FontFamily = "맑은 고딕";
        run.SetColor("757575");
    }

    private static void SetCell(XWPFTable table, int row, int col, string text)
    {
        var cell = table.GetRow(row).GetCell(col);
        cell.SetText(text);
    }
}
