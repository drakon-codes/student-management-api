
using ModelContextProtocol.Server;
using StudentManagementAPI.Services;
using StudentManagementAPI.DTOs;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;

namespace StudentManagementAPI.Mcp;

[McpServerToolType]
public class StudentTools
{
    // TOOL 1: Get all students
    [McpServerTool(Name = "get_students")]
    [Description("Retrieve all students from the Student Management System.")]
    public async Task<object> GetStudents(
        IStudentService studentService)
    {
        var students = await studentService.GetAllStudentsAsync();

        return students.Select(student => new
        {
            student.StudentId,
            student.FirstName,
            student.LastName,
            student.Email,
            student.Phone,
            student.DepartmentId
        }).ToList();
    }

    // TOOL 2: Get student by ID
    [McpServerTool(Name = "get_student_by_id")]
    [Description("Retrieve a student by their unique student ID, including date of birth.")]
    public async Task<object> GetStudentById(
        int studentId,
        IStudentService studentService)
    {
        var student = await studentService.GetStudentByIdAsync(studentId);

        if (student == null)
        {
            return new
            {
                Success = false,
                Message = $"Student with ID {studentId} was not found."
            };
        }

        return new
        {
            student.StudentId,
            student.FirstName,
            student.LastName,
            student.Email,
            student.Phone,
            student.DateOfBirth,
            student.DepartmentId
        };
    }

    // TOOL 3: Get departments
    [McpServerTool(Name = "get_departments")]
    [Description("Retrieve all departments along with their student counts.")]
    public async Task<object> GetDepartments(
        IDepartmentService departmentService)
    {
        var departments = await departmentService.GetAllDepartmentsAsync();

        return departments.Select(department => new
        {
            department.DepartmentId,
            department.DepartmentName,
            department.StudentCount
        }).ToList();
    }

    // TOOL 4: Create student
    [McpServerTool(Name = "create_student")]
    [Description("Create a new student after validating the input. Requires an existing department ID. Use YYYY-MM-DD for date of birth.")]
    public async Task<object> CreateStudent(
        string firstName,
        string lastName,
        string email,
        int departmentId,
        IStudentService studentService,
        string phone = "",
        string dateOfBirth = "")
    {
        DateTime? parsedDateOfBirth = null;

        if (!string.IsNullOrWhiteSpace(dateOfBirth))
        {
            if (!DateTime.TryParseExact(
                dateOfBirth,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
            {
                return new
                {
                    Success = false,
                    Message = "Invalid date format. Use YYYY-MM-DD."
                };
            }

            parsedDateOfBirth = parsedDate;
        }

        var studentDto = new CreateStudentDto
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone,
            DateOfBirth = parsedDateOfBirth,
            DepartmentId = departmentId
        };

        var validationResults = new List<ValidationResult>();

        bool isValid = Validator.TryValidateObject(
            studentDto,
            new ValidationContext(studentDto),
            validationResults,
            validateAllProperties: true
        );

        if (!isValid)
        {
            return new
            {
                Success = false,
                Message = "Student validation failed.",
                Errors = validationResults
                    .Select(error => error.ErrorMessage)
                    .ToList()
            };
        }

        if (await studentService.EmailExistsAsync(studentDto.Email))
        {
            return new
            {
                Success = false,
                Message = "A student with this email already exists."
            };
        }

        if (!await studentService.DepartmentExistsAsync(departmentId))
        {
            return new
            {
                Success = false,
                Message = "The specified department does not exist."
            };
        }

        var student = await studentService.CreateStudentAsync(studentDto);

        return new
        {
            Success = true,
            Message = "Student created successfully.",
            Student = new
            {
                student.StudentId,
                student.FirstName,
                student.LastName,
                student.Email,
                student.Phone,
                student.DateOfBirth,
                student.DepartmentId
            }
        };
    }

    // TOOL 5: Update student
    [McpServerTool(Name = "update_student")]
    [Description("Update an existing student using their student ID. All required student details must be provided. Use YYYY-MM-DD for date of birth.")]
    public async Task<object> UpdateStudent(
        int studentId,
        string firstName,
        string lastName,
        string email,
        int departmentId,
        IStudentService studentService,
        string phone = "",
        string dateOfBirth = "")
    {
        // 1. Check whether student exists
        var existingStudent =
            await studentService.GetStudentByIdAsync(studentId);

        if (existingStudent == null)
        {
            return new
            {
                Success = false,
                Message = $"Student with ID {studentId} was not found."
            };
        }

        // 2. Parse optional date of birth
        DateTime? parsedDateOfBirth = null;

        if (!string.IsNullOrWhiteSpace(dateOfBirth))
        {
            if (!DateTime.TryParseExact(
                dateOfBirth,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
            {
                return new
                {
                    Success = false,
                    Message = "Invalid date format. Use YYYY-MM-DD."
                };
            }

            parsedDateOfBirth = parsedDate;
        }

        // 3. Create update DTO
        var studentDto = new UpdateStudentDto
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone,
            DateOfBirth = parsedDateOfBirth,
            DepartmentId = departmentId
        };

        // 4. Validate DTO
        var validationResults = new List<ValidationResult>();

        bool isValid = Validator.TryValidateObject(
            studentDto,
            new ValidationContext(studentDto),
            validationResults,
            validateAllProperties: true
        );

        if (!isValid)
        {
            return new
            {
                Success = false,
                Message = "Student validation failed.",
                Errors = validationResults
                    .Select(error => error.ErrorMessage)
                    .ToList()
            };
        }

        // 5. Check duplicate email, excluding current student
        if (await studentService.EmailExistsAsync(
            studentDto.Email, studentId))
        {
            return new
            {
                Success = false,
                Message = "Another student already uses this email."
            };
        }

        // 6. Check department existence
        if (!await studentService.DepartmentExistsAsync(departmentId))
        {
            return new
            {
                Success = false,
                Message = "The specified department does not exist."
            };
        }

        // 7. Update using existing StudentService
        bool updated = await studentService.UpdateStudentAsync(
            studentId,
            studentDto
        );

        if (!updated)
        {
            return new
            {
                Success = false,
                Message = "Student could not be updated."
            };
        }

        // 8. Retrieve updated student
        var updatedStudent =
            await studentService.GetStudentByIdAsync(studentId);

        return new
        {
            Success = true,
            Message = "Student updated successfully.",
            Student = new
            {
                updatedStudent!.StudentId,
                updatedStudent.FirstName,
                updatedStudent.LastName,
                updatedStudent.Email,
                updatedStudent.Phone,
                updatedStudent.DateOfBirth,
                updatedStudent.DepartmentId
            }
        };
    }

    // TOOL 6: Delete student
    [McpServerTool(Name = "delete_student")]
    [Description("Delete a student by ID. First check the student details. Deletion requires explicit confirmation by setting confirm to true.")]
    public async Task<object> DeleteStudent(
        int studentId,
        bool confirm,
        IStudentService studentService)
    {
        // 1. Check whether student exists
        var student = await studentService.GetStudentByIdAsync(studentId);

        if (student == null)
        {
            return new
            {
                Success = false,
                Message = $"Student with ID {studentId} was not found."
            };
        }

        // 2. Require explicit confirmation
        if (!confirm)
        {
            return new
            {
                Success = false,
                RequiresConfirmation = true,
                Message = "Deletion not performed. Review the student details and call again with confirm = true.",
                Student = new
                {
                    student.StudentId,
                    student.FirstName,
                    student.LastName,
                    student.Email
                }
            };
        }

        // 3. Delete using existing StudentService
        bool deleted = await studentService.DeleteStudentAsync(studentId);

        if (!deleted)
        {
            return new
            {
                Success = false,
                Message = "Student could not be deleted."
            };
        }

        // 4. Return confirmation
        return new
        {
            Success = true,
            Message = $"Student {studentId} was deleted successfully.",
            DeletedStudentId = studentId
        };
    }

    // TOOL 7: Search students
    [McpServerTool(Name = "search_students")]
    [Description("Search students by name, email, department name, or student ID. Provide a search term.")]
    public async Task<object> SearchStudents(
        string searchTerm,
        IStudentService studentService)
    {
        // 1. Validate search input
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return new
            {
                Success = false,
                Message = "Please provide a search term."
            };
        }

        searchTerm = searchTerm.Trim();

        // 2. Retrieve students with department information
        var students = await studentService.GetAllStudentsAsync();

        // 3. Check whether the search term is a student ID
        bool isStudentId = int.TryParse(
            searchTerm,
            out int parsedStudentId
        );

        // 4. Filter matching students
        var results = students
            .Where(student =>
                (isStudentId &&
                 student.StudentId == parsedStudentId)

                || student.FirstName.Contains(
                    searchTerm,
                    StringComparison.OrdinalIgnoreCase
                )

                || student.LastName.Contains(
                    searchTerm,
                    StringComparison.OrdinalIgnoreCase
                )

                || student.Email.Contains(
                    searchTerm,
                    StringComparison.OrdinalIgnoreCase
                )

                || (student.Department != null &&
                    student.Department.DepartmentName.Contains(
                        searchTerm,
                        StringComparison.OrdinalIgnoreCase
                    ))
            )
            .Select(student => new
            {
                student.StudentId,
                student.FirstName,
                student.LastName,
                student.Email,
                student.Phone,
                student.DepartmentId,
                DepartmentName =
                    student.Department?.DepartmentName
            })
            .ToList();

        // 5. Return search results
        return new
        {
            Success = true,
            SearchTerm = searchTerm,
            TotalResults = results.Count,
            Message = results.Count > 0
                ? "Matching students found."
                : "No matching students found.",
            Students = results
        };
    }

    // TOOL 8: Get Student Statistics
    [McpServerTool(Name = "get_student_statistics")]
    [Description("Get overall student statistics, department-wise student counts, students without phone numbers, and average students per department.")]
    public async Task<object> GetStudentStatistics(
        IStudentService studentService,
        IDepartmentService departmentService)
    {
        var students = await studentService.GetAllStudentsAsync();
        var departments = await departmentService.GetAllDepartmentsAsync();

        int totalStudents = students.Count;
        int totalDepartments = departments.Count;

        var departmentStatistics = departments.Select(department => new
        {
            department.DepartmentId,
            department.DepartmentName,
            department.StudentCount
        }).ToList();

        int studentsWithoutPhone = students.Count(student =>
            string.IsNullOrWhiteSpace(student.Phone));

        double averageStudentsPerDepartment = totalDepartments > 0
            ? Math.Round((double)totalStudents / totalDepartments, 2)
            : 0;

        return new
        {
            Success = true,
            TotalStudents = totalStudents,
            TotalDepartments = totalDepartments,
            StudentsWithoutPhone = studentsWithoutPhone,
            AverageStudentsPerDepartment = averageStudentsPerDepartment,
            DepartmentStatistics = departmentStatistics
        };
    }

    // TOOL 9: Get Department By ID
    [McpServerTool(Name = "get_department_by_id")]
    [Description("Retrieve a specific department using its department ID, including its student count.")]
    public async Task<object> GetDepartmentById(
        int departmentId,
        IDepartmentService departmentService)
    {
        if (departmentId <= 0)
        {
            return new
            {
                Success = false,
                Message = "Please provide a valid department ID."
            };
        }

        var department = await departmentService.GetDepartmentByIdAsync(departmentId);

        if (department == null)
        {
            return new
            {
                Success = false,
                Message = $"Department with ID {departmentId} was not found."
            };
        }

        return new
        {
            Success = true,
            DepartmentId = department.DepartmentId,
            DepartmentName = department.DepartmentName,
            StudentCount = department.StudentCount
        };
    }

    // TOOL 10: Create Department
    [McpServerTool(Name = "create_department")]
    [Description("Create a new department. Checks for duplicate department names before creating.")]
    public async Task<object> CreateDepartment(
        string departmentName,
        IDepartmentService departmentService)
    {
        if (string.IsNullOrWhiteSpace(departmentName))
        {
            return new
            {
                Success = false,
                Message = "Department name cannot be empty."
            };
        }

        departmentName = departmentName.Trim();

        bool alreadyExists =
            await departmentService.DepartmentNameExistsAsync(departmentName);

        if (alreadyExists)
        {
            return new
            {
                Success = false,
                Message = "A department with this name already exists."
            };
        }

        var departmentDto = new CreateDepartmentDto
        {
            DepartmentName = departmentName
        };

        var createdDepartment =
            await departmentService.CreateDepartmentAsync(departmentDto);

        return new
        {
            Success = true,
            Message = "Department created successfully.",
            DepartmentId = createdDepartment.DepartmentId,
            DepartmentName = createdDepartment.DepartmentName,
            StudentCount = createdDepartment.StudentCount
        };
    }

    // TOOL 11: Update Department
    [McpServerTool(Name = "update_department")]
    [Description("Update the name of an existing department. Checks for duplicate names.")]
    public async Task<object> UpdateDepartment(
        int departmentId,
        string departmentName,
        IDepartmentService departmentService)
    {
        if (departmentId <= 0)
        {
            return new
            {
                Success = false,
                Message = "Please provide a valid department ID."
            };
        }

        if (string.IsNullOrWhiteSpace(departmentName))
        {
            return new
            {
                Success = false,
                Message = "Department name cannot be empty."
            };
        }

        departmentName = departmentName.Trim();

        var existingDepartment =
            await departmentService.GetDepartmentByIdAsync(departmentId);

        if (existingDepartment == null)
        {
            return new
            {
                Success = false,
                Message = $"Department with ID {departmentId} was not found."
            };
        }

        bool nameExists =
            await departmentService.DepartmentNameExistsAsync(
                departmentName,
                departmentId);

        if (nameExists)
        {
            return new
            {
                Success = false,
                Message = "Another department already uses this name."
            };
        }

        var updateDto = new UpdateDepartmentDto
        {
            DepartmentName = departmentName
        };

        var updatedDepartment =
            await departmentService.UpdateDepartmentAsync(
                departmentId,
                updateDto);

        if (updatedDepartment == null)
        {
            return new
            {
                Success = false,
                Message = "Department could not be updated."
            };
        }

        return new
        {
            Success = true,
            Message = "Department updated successfully.",
            DepartmentId = updatedDepartment.DepartmentId,
            DepartmentName = updatedDepartment.DepartmentName,
            StudentCount = updatedDepartment.StudentCount
        };
    }

    // TOOL 12: Delete Department
    [McpServerTool(Name = "delete_department")]
    [Description("Delete a department by ID. Departments containing students cannot be deleted. Requires explicit confirmation.")]
    public async Task<object> DeleteDepartment(
        int departmentId,
        bool confirm,
        IDepartmentService departmentService)
    {
        if (departmentId <= 0)
        {
            return new
            {
                Success = false,
                Message = "Please provide a valid department ID."
            };
        }

        var department =
            await departmentService.GetDepartmentByIdAsync(departmentId);

        if (department == null)
        {
            return new
            {
                Success = false,
                Message = $"Department with ID {departmentId} was not found."
            };
        }

        if (!confirm)
        {
            return new
            {
                Success = false,
                RequiresConfirmation = true,
                Message = "Please confirm before deleting this department.",
                DepartmentId = department.DepartmentId,
                DepartmentName = department.DepartmentName,
                StudentCount = department.StudentCount
            };
        }

        var result =
            await departmentService.DeleteDepartmentAsync(departmentId);

        return result switch
        {
            DepartmentDeleteResult.Deleted => new
            {
                Success = true,
                Message = "Department deleted successfully.",
                DepartmentId = departmentId
            },

            DepartmentDeleteResult.NotFound => new
            {
                Success = false,
                Message = "Department was not found."
            },

            DepartmentDeleteResult.HasStudents => new
            {
                Success = false,
                Message = "Cannot delete this department because students are assigned to it."
            },

            _ => new
            {
                Success = false,
                Message = "Unknown department deletion result."
            }
        };
    }

    // TOOL 13: Get Students By Department
    [McpServerTool(Name = "get_students_by_department")]
    [Description("Retrieve all students belonging to a specific department ID.")]
    public async Task<object> GetStudentsByDepartment(
        int departmentId,
        IStudentService studentService,
        IDepartmentService departmentService)
    {
        if (departmentId <= 0)
        {
            return new
            {
                Success = false,
                Message = "Please provide a valid department ID."
            };
        }

        var department =
            await departmentService.GetDepartmentByIdAsync(departmentId);

        if (department == null)
        {
            return new
            {
                Success = false,
                Message = $"Department with ID {departmentId} was not found."
            };
        }

        var students = await studentService.GetAllStudentsAsync();

        var results = students
            .Where(student => student.DepartmentId == departmentId)
            .Select(student => new
            {
                student.StudentId,
                student.FirstName,
                student.LastName,
                student.Email,
                student.Phone
            })
            .ToList();

        return new
        {
            Success = true,
            DepartmentId = department.DepartmentId,
            DepartmentName = department.DepartmentName,
            TotalStudents = results.Count,
            Students = results
        };
    }
}
