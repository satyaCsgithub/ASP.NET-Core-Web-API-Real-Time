using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETWebAPI.Data;
using NETWebAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.OutputCaching;
using Asp.Versioning;
using Microsoft.Extensions.Caching.Hybrid;
using EmployeeWebAPI;

namespace NETWebAPI.Controllers
{
    //[Authorize]
    [ApiController]
    //[ApiVersion(1.0)]
    [Route("api/[controller]")]
    //[Route("api/v{version:apiVersion}/[controller]")]
    [EnableRateLimiting("fixed")]
    [EnableCors("AllowFrontEnd")] //applied to whole controller
    public class EmployeesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly HybridCache _cache;
        private readonly ILogger<EmployeesController> _logger;

        // public EmployeesController(AppDbContext context, HybridCache cache)
        // {
        //     _context = context;
        //     _cache = cache;
        // }

        public EmployeesController(AppDbContext context, HybridCache cache, ILogger<EmployeesController> logger)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
        }

        // GET api/employees
        //[Authorize]
        //[EnableCors("AllowFrontEnd")] //applied to specific http methods
        //[DisableCors]
        //[HttpGet]
        //[OutputCache(PolicyName = "ApiCache")]
        // public async Task<ActionResult<IEnumerable<Employee>>> GetEmployees()
        // {
        //     return await _context.Employees.ToListAsync();
        // }

        //For Hybrid cache

        //     [HttpGet]
        //     public async Task<IActionResult> GetEmployees(
        // CancellationToken cancellationToken)
        //     {
        //         bool fetchedFromDatabase = false;

        //         //     await _context.Database.ExecuteSqlRawAsync(
        //         // "WAITFOR DELAY '00:01:00'");

        //         var employees = await _cache.GetOrCreateAsync(
        //             "employees:all",
        //             async token =>
        //             {
        //                 fetchedFromDatabase = true;

        //                 return await _context.Employees
        //                     .AsNoTracking()
        //                     .ToListAsync(token);
        //             },
        //             new HybridCacheEntryOptions
        //             {
        //                 Expiration = TimeSpan.FromMinutes(5),
        //                 LocalCacheExpiration = TimeSpan.FromMinutes(2)
        //             },
        //             tags: ["employees"],
        //             cancellationToken: cancellationToken
        //         );

        //         string message = fetchedFromDatabase
        //             ? "Fetching employees from database."
        //             : "Fetching employees from cache.";

        //         Console.WriteLine(message);

        //         return Ok(new
        //         {
        //             message,
        //             data = employees
        //         });
        //     }

        //For Hybrid cache

        //Loki check for get()
        //     [HttpGet]
        //     public async Task<IActionResult> GetEmployees(
        // CancellationToken cancellationToken)
        //     {
        //         _logger.LogInformation("GetEmployees API called");

        //         try
        //         {
        //             bool fetchedFromDatabase = false;

        //             var employees = await _cache.GetOrCreateAsync(
        //                 "employees:all",
        //                 async token =>
        //                 {
        //                     fetchedFromDatabase = true;

        //                     return await _context.Employees
        //                         .AsNoTracking()
        //                         .ToListAsync(token);
        //                 },
        //                 new HybridCacheEntryOptions
        //                 {
        //                     Expiration = TimeSpan.FromMinutes(5),
        //                     LocalCacheExpiration = TimeSpan.FromMinutes(2)
        //                 },
        //                 tags: ["employees"],
        //                 cancellationToken: cancellationToken
        //             );

        //             // 404 - Not Found
        //             if (employees == null || employees.Count == 0)
        //             {
        //                 _logger.LogWarning(
        //                     "404 Not Found: No employees found.");

        //                 return NotFound(new
        //                 {
        //                     statusCode = 404,
        //                     message = "No employees found."
        //                 });
        //             }

        //             string message = fetchedFromDatabase
        //                 ? "Fetching employees from database."
        //                 : "Fetching employees from cache.";

        //             _logger.LogInformation(
        //                 "Retrieved {Count} employees. {Message}",
        //                 employees.Count,
        //                 message);

        //             return Ok(new
        //             {
        //                 message,
        //                 data = employees
        //             });
        //         }
        //         catch (OperationCanceledException)
        //             when (cancellationToken.IsCancellationRequested)
        //         {
        //             _logger.LogInformation(
        //                 "GetEmployees request was cancelled.");

        //             throw;
        //         }
        //         catch (Microsoft.Data.SqlClient.SqlException ex)
        //         {
        //             // 503 - Service Unavailable
        //             _logger.LogError(
        //                 ex,
        //                 "503 Service Unavailable: Database connection failed while fetching employees.");

        //             return StatusCode(503, new
        //             {
        //                 statusCode = 503,
        //                 message = "Database service is temporarily unavailable."
        //             });
        //         }
        //         catch (Exception ex)
        //         {
        //             // 500 - Internal Server Error
        //             _logger.LogError(
        //                 ex,
        //                 "500 Internal Server Error: Failed to retrieve employees.");

        //             return StatusCode(500, new
        //             {
        //                 statusCode = 500,
        //                 message = "An unexpected error occurred."
        //             });
        //         }
        //     }


        [HttpGet]
        public async Task<IActionResult> GetEmployees(
            CancellationToken cancellationToken)
        {
            using var activity =
                EmployeeTracing.ActivitySource.StartActivity("GetEmployees");

            activity?.SetTag("employee.operation", "GetAll");

            _logger.LogInformation("GetEmployees API called");

            try
            {
                bool fetchedFromDatabase = false;

                var employees = await _cache.GetOrCreateAsync(
                    "employees:all",
                    async token =>
                    {
                        fetchedFromDatabase = true;

                        return await _context.Employees
                            .AsNoTracking()
                            .ToListAsync(token);
                    },
                    new HybridCacheEntryOptions
                    {
                        Expiration = TimeSpan.FromMinutes(5),
                        LocalCacheExpiration = TimeSpan.FromMinutes(2)
                    },
                    tags: ["employees"],
                    cancellationToken: cancellationToken
                );

                activity?.SetTag("employee.count", employees?.Count ?? 0);

                // 404 - Not Found
                if (employees == null || employees.Count == 0)
                {
                    _logger.LogWarning(
                        "404 Not Found: No employees found.");

                    return NotFound(new
                    {
                        statusCode = 404,
                        message = "No employees found."
                    });
                }

                string message = fetchedFromDatabase
                    ? "Fetching employees from database."
                    : "Fetching employees from cache.";

                _logger.LogInformation(
                    "Retrieved {Count} employees. {Message}",
                    employees.Count,
                    message);

                return Ok(new
                {
                    message,
                    data = employees
                });
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogInformation(
                    "GetEmployees request was cancelled.");

                throw;
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
            {
                // 503 - Service Unavailable
                _logger.LogError(
                    ex,
                    "503 Service Unavailable: Database connection failed while fetching employees.");

                return StatusCode(503, new
                {
                    statusCode = 503,
                    message = "Database service is temporarily unavailable."
                });
            }
            catch (Exception ex)
            {
                // 500 - Internal Server Error
                _logger.LogError(
                    ex,
                    "500 Internal Server Error: Failed to retrieve employees.");

                return StatusCode(500, new
                {
                    statusCode = 500,
                    message = "An unexpected error occurred."
                });
            }
        }

        //Loki check for get()

        // GET api/employees/id
        //[Authorize]
        //[HttpGet("{id}")]
        //[MapToApiVersion(1.0)]
        //[DisableCors] //opt-out a specific action
        // public async Task<ActionResult<Employee>> GetEmployeeById(int id)
        // {
        //     var employee = await _context.Employees.FindAsync(id);

        //     if (employee == null)
        //     {
        //         return NotFound(new
        //         {
        //             message = $"Employee with ID {id} not found."
        //         });
        //     }
        //     return employee;
        // }

        //For hybrid cache
        // GET: api/Employee/5
        //     [HttpGet("{id:int}")]
        //     public async Task<IActionResult> GetEmployeeById(
        // int id,
        // CancellationToken cancellationToken)
        //     {
        //         bool fetchedFromDatabase = false;

        //         var employee = await _cache.GetOrCreateAsync(
        //             $"employees:{id}",
        //             async token =>
        //             {
        //                 fetchedFromDatabase = true;

        //                 return await _context.Employees
        //                     .AsNoTracking()
        //                     .FirstOrDefaultAsync(
        //                         e => e.EmployeeID == id,
        //                         token);
        //             },
        //             new HybridCacheEntryOptions
        //             {
        //                 Expiration = TimeSpan.FromMinutes(5),
        //                 LocalCacheExpiration = TimeSpan.FromMinutes(2)
        //             },
        //             tags: ["employees"],
        //             cancellationToken: cancellationToken
        //         );

        //         if (employee is null)
        //         {
        //             return NotFound(new
        //             {
        //                 message = $"Employee with ID {id} not found."
        //             });
        //         }

        //         string message = fetchedFromDatabase
        //             ? $"Fetching employee with ID {id} from database."
        //             : $"Fetching employee with ID {id} from cache.";

        //         return Ok(new
        //         {
        //             message,
        //             data = employee
        //         });
        //     }
        //For hybrid cache

        //loki
        //     [HttpGet("{id:int}")]
        //     public async Task<IActionResult> GetEmployeeById(
        // int id,
        // CancellationToken cancellationToken)
        //     {
        //         _logger.LogInformation(
        //             "GetEmployeeById API called for Employee ID: {Id}",
        //             id);

        //         try
        //         {
        //             bool fetchedFromDatabase = false;

        //             var employee = await _cache.GetOrCreateAsync(
        //                 $"employees:{id}",
        //                 async token =>
        //                 {
        //                     fetchedFromDatabase = true;

        //                     return await _context.Employees
        //                         .AsNoTracking()
        //                         .FirstOrDefaultAsync(
        //                             e => e.EmployeeID == id,
        //                             token);
        //                 },
        //                 new HybridCacheEntryOptions
        //                 {
        //                     Expiration = TimeSpan.FromMinutes(5),
        //                     LocalCacheExpiration = TimeSpan.FromMinutes(2)
        //                 },
        //                 tags: ["employees"],
        //                 cancellationToken: cancellationToken
        //             );

        //             // 404 - Not Found
        //             if (employee is null)
        //             {
        //                 _logger.LogWarning(
        //                     "404 Not Found: Employee with ID {Id} not found.",
        //                     id);

        //                 return NotFound(new
        //                 {
        //                     statusCode = 404,
        //                     message = $"Employee with ID {id} not found."
        //                 });
        //             }

        //             string message = fetchedFromDatabase
        //                 ? $"Fetching employee with ID {id} from database."
        //                 : $"Fetching employee with ID {id} from cache.";

        //             _logger.LogInformation(
        //                 "Successfully retrieved employee with ID {Id}. {Message}",
        //                 id,
        //                 message);

        //             return Ok(new
        //             {
        //                 message,
        //                 data = employee
        //             });
        //         }
        //         catch (OperationCanceledException)
        //             when (cancellationToken.IsCancellationRequested)
        //         {
        //             _logger.LogInformation(
        //                 "GetEmployeeById request cancelled for Employee ID {Id}.",
        //                 id);

        //             throw;
        //         }
        //         catch (Microsoft.Data.SqlClient.SqlException ex)
        //         {
        //             // 503 - Service Unavailable
        //             _logger.LogError(
        //                 ex,
        //                 "503 Service Unavailable: Database connection failed while fetching Employee ID {Id}.",
        //                 id);

        //             return StatusCode(503, new
        //             {
        //                 statusCode = 503,
        //                 message = "Database service is temporarily unavailable."
        //             });
        //         }
        //         catch (Exception ex)
        //         {
        //             // 500 - Internal Server Error
        //             _logger.LogError(
        //                 ex,
        //                 "500 Internal Server Error: Failed to retrieve Employee ID {Id}.",
        //                 id);

        //             return StatusCode(500, new
        //             {
        //                 statusCode = 500,
        //                 message = "An unexpected error occurred."
        //             });
        //         }
        //     }


        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetEmployeeById(
            int id,
            CancellationToken cancellationToken)
        {
            using var activity =
                EmployeeTracing.ActivitySource.StartActivity("GetEmployeeById");

            activity?.SetTag("employee.operation", "GetById");
            activity?.SetTag("employee.id", id);

            _logger.LogInformation(
                "GetEmployeeById API called for Employee ID: {Id}",
                id);

            try
            {
                bool fetchedFromDatabase = false;

                var employee = await _cache.GetOrCreateAsync(
                    $"employees:{id}",
                    async token =>
                    {
                        fetchedFromDatabase = true;

                        return await _context.Employees
                            .AsNoTracking()
                            .FirstOrDefaultAsync(
                                e => e.EmployeeID == id,
                                token);
                    },
                    new HybridCacheEntryOptions
                    {
                        Expiration = TimeSpan.FromMinutes(5),
                        LocalCacheExpiration = TimeSpan.FromMinutes(2)
                    },
                    tags: ["employees"],
                    cancellationToken: cancellationToken
                );

                activity?.SetTag(
                    "employee.found",
                    employee != null);

                // 404 - Not Found
                if (employee is null)
                {
                    _logger.LogWarning(
                        "404 Not Found: Employee with ID {Id} not found.",
                        id);

                    return NotFound(new
                    {
                        statusCode = 404,
                        message = $"Employee with ID {id} not found."
                    });
                }

                string message = fetchedFromDatabase
                    ? $"Fetching employee with ID {id} from database."
                    : $"Fetching employee with ID {id} from cache.";

                _logger.LogInformation(
                    "Successfully retrieved employee with ID {Id}. {Message}",
                    id,
                    message);

                return Ok(new
                {
                    message,
                    data = employee
                });
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogInformation(
                    "GetEmployeeById request cancelled for Employee ID {Id}.",
                    id);

                throw;
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
            {
                // 503 - Service Unavailable
                _logger.LogError(
                    ex,
                    "503 Service Unavailable: Database connection failed while fetching Employee ID {Id}.",
                    id);

                return StatusCode(503, new
                {
                    statusCode = 503,
                    message = "Database service is temporarily unavailable."
                });
            }
            catch (Exception ex)
            {
                // 500 - Internal Server Error
                _logger.LogError(
                    ex,
                    "500 Internal Server Error: Failed to retrieve Employee ID {Id}.",
                    id);

                return StatusCode(500, new
                {
                    statusCode = 500,
                    message = "An unexpected error occurred."
                });
            }
        }
        //loki

        // POST: api/employees
        [HttpPost]
        public async Task<ActionResult<Employee>> CreateEmployee([FromForm] Employee employee, CancellationToken cancellationToken)
        {
            employee.CreatedAt = DateTime.Now;

            if (employee.EmployeeImage != null && employee.EmployeeImage.Length > 0)
            {
                var uploadFolder = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    "uploads");

                if (!Directory.Exists(uploadFolder))
                {
                    Directory.CreateDirectory(uploadFolder);
                }

                var fileName = Guid.NewGuid().ToString() +
                               Path.GetExtension(employee.EmployeeImage.FileName);

                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await employee.EmployeeImage.CopyToAsync(stream);
                }

                employee.ImagePath = "uploads/" + fileName;
            }
            else
            {
                employee.ImagePath = "uploads/NoImage.jpg";
            }

            _context.Employees.Add(employee);
            await _context.SaveChangesAsync(cancellationToken);

            // Invalidate cached employee lists
            await _cache.RemoveByTagAsync(
                "employees",
                cancellationToken);

            return CreatedAtAction(nameof(GetEmployeeById),
                new { id = employee.EmployeeID }, employee);
        }

        // PUT: api/employees/14
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateEmployee(
            int id,
            [FromForm] Employee employee, CancellationToken cancellationToken)
        {
            if (id != employee.EmployeeID)
            {
                return BadRequest();
            }

            var existingEmployee = await _context.Employees.FindAsync(id);

            if (existingEmployee == null)
            {
                return NotFound();
            }

            // Update employee details
            existingEmployee.FirstName = employee.FirstName;
            existingEmployee.LastName = employee.LastName;
            existingEmployee.Email = employee.Email;
            existingEmployee.HireDate = employee.HireDate;
            existingEmployee.Salary = employee.Salary;

            // Upload new image (if selected)
            if (employee.EmployeeImage != null && employee.EmployeeImage.Length > 0)
            {
                var uploadFolder = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    "uploads");

                if (!Directory.Exists(uploadFolder))
                {
                    Directory.CreateDirectory(uploadFolder);
                }

                // Delete old image (except NoImage.jpg)
                if (!string.IsNullOrEmpty(existingEmployee.ImagePath) &&
                    existingEmployee.ImagePath != "uploads/NoImage.jpg")
                {
                    var oldImage = Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot",
                        existingEmployee.ImagePath.Replace("/", Path.DirectorySeparatorChar.ToString()));

                    if (System.IO.File.Exists(oldImage))
                    {
                        System.IO.File.Delete(oldImage);
                    }
                }

                // Save new image
                var fileName = Guid.NewGuid().ToString() +
                               Path.GetExtension(employee.EmployeeImage.FileName);

                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await employee.EmployeeImage.CopyToAsync(stream);
                }

                existingEmployee.ImagePath = "uploads/" + fileName;
            }

            existingEmployee.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync(cancellationToken);

            // Invalidate cached employee lists
            await _cache.RemoveByTagAsync(
                "employees",
                cancellationToken);

            return Ok(existingEmployee);
        }

        // DELETE: api/employees/14

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEmployee(int id, CancellationToken cancellationToken)
        {
            try
            {
                var employee = await _context.Employees.FindAsync(id);

                if (employee == null)
                {
                    return NotFound(new
                    {
                        message = $"Employee with ID {id} not found."
                    });
                }

                // Delete employee image (except NoImage.jpg)
                if (!string.IsNullOrEmpty(employee.ImagePath) &&
                    employee.ImagePath != "uploads/NoImage.jpg")
                {
                    var imagePath = Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot",
                        employee.ImagePath.Replace("/", Path.DirectorySeparatorChar.ToString()));

                    if (System.IO.File.Exists(imagePath))
                    {
                        System.IO.File.Delete(imagePath);
                    }
                }

                // Delete employee from database
                _context.Employees.Remove(employee);
                await _context.SaveChangesAsync(cancellationToken);

                // Invalidate cached employee lists
                await _cache.RemoveByTagAsync(
                    "employees",
                    cancellationToken);

                return Ok(new
                {
                    message = $"Employee with ID {id} deleted successfully."
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    message = "An error occurred while deleting the employee."
                });
            }
        }
    }
}