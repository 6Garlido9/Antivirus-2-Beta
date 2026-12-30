rule WinDefender2_SelfTest
{
    meta:
        KicomAV = "WinDefender2.SelfTest"
        description = "Harmless local scanner self-test marker"
    strings:
        $marker = "WD2_SELFTEST_7F91A6"
    condition:
        $marker
}
