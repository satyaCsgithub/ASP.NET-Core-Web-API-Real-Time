using System.Diagnostics;

namespace EmployeeWebAPI
{
    public static class EmployeeTracing
    {
        public static readonly ActivitySource ActivitySource =
            new ActivitySource("EmployeeWebAPI");
    }
}