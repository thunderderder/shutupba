using System;

internal static class ReminderCheck
{
    private static void Require(bool ok, string reason)
    {
        if (!ok) { Console.Error.WriteLine(reason); Environment.Exit(1); }
    }

    public static void Main()
    {
        foreach (double[] gaps in new double[][] {
            new double[] {4,9,16,24,13,7}, new double[] {3.1,3.2,8,3.1,20,14}, new double[] {4,22}
        })
        foreach (double dt in new double[] {0.135,0.15,0.2,0.25})
        {
            Reminder gate = new Reminder();
            int alerts = 0;
            for (int i = 0; i*dt < 12; i++)
            {
                if (gate.Sample(i*dt, gaps[i%gaps.Length], 3, 8, 120))
                {
                    Require(i*dt >= 8 && i*dt < 8.26, "Hold duration");
                    alerts++;
                }
                Require(!gate.Moving, "Variable open gap marked as speech");
            }
            Require(alerts == 1, "Expected one alert");
        }
        Reminder r = new Reminder();
        for (int i=0; i<60; i++)
        {
            r.Sample(i*.15, i==12 ? 1.9 : (i%2==0 ? 2.7 : 9), 3, 8, 120);
            Require(!r.Moving, "One dip or threshold noise counted as speech");
        }
        r = new Reminder();
        for (int i=0; i<=8; i++)
            r.Sample(i*.15, i%2==0 ? 10 : 1.9, 3, 8, 120);
        Require(r.Moving && r.Seconds==0, "Repeated near closures not excluded");
        bool resumed = false;
        for (int i=9; i<=70; i++)
            resumed |= r.Sample(i*.15, i%2==0 ? 18 : 6, 3, 8, 120);
        Require(resumed && !r.Moving, "Did not resume after speech");
        r = new Reminder();
        for (int i=0; i<40; i++) r.Sample(i*.15, 7, 3, 8, 120);
        for (int i=40; i<48; i++) r.Sample(i*.15, 1.9, 3, 8, 120);
        Require(r.Seconds==0 && !r.Moving, "Closure must break hold");
        for (int i=48; i<80; i++) r.Sample(i*.15, 7, 3, 8, 120);
        Require(r.Seconds>3, "Hold did not restart");
        r.Sample(12, double.NaN, 3, 8, 120);
        Require(!r.Fast && double.IsNaN(r.Gap), "Lost tracking");
        Console.WriteLine("PASS: varying gaps, timing, cooldown, noise, repeated closures, recovery, lost tracking");
    }
}
