using System.Text;
using DirectoryScanner.Core.Models;

namespace DirectoryScanner.Tests.Helpers;

internal static class TreeAssert
{
    public static string SerializeTree(DirectoryNode root)
    {
        var builder = new StringBuilder();
        AppendNode(root, builder, 0);
        return builder.ToString();
    }

    private static void AppendNode(ScanNodeBase node, StringBuilder builder, int depth)
    {
        builder.Append(' ', depth * 2);
        builder.Append(node.IsDirectory ? "DIR" : "FILE");
        builder.Append('|');
        builder.Append(node.Name);
        builder.Append('|');
        builder.Append(node.SizeBytes);
        builder.Append('|');
        builder.Append(Math.Round(node.PercentOfParent, 4));
        builder.AppendLine();

        if (node is not DirectoryNode directory)
        {
            return;
        }

        foreach (var child in directory.Children)
        {
            AppendNode(child, builder, depth + 1);
        }
    }
}
