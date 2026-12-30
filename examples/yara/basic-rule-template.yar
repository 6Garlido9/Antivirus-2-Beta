rule ReplaceWithYourRuleName
{
    meta:
        KicomAV = "WD2.Example.Template"
        description = "Harmless starter rule. Replace the marker with a pattern you have permission to use."

    strings:
        $marker = "WD2_BUILDER_EXAMPLE_MARKER"

    condition:
        $marker
}
