using System.Text.Json.Nodes;
using ERP.Tests.Infrastructure;

namespace ERP.Tests;

/// <summary>الموارد البشرية: ملف الموظف (وثائق وعقد وقسم)، تنبيهات الانتهاء، المؤشرات، وصلاحية الشاشة.</summary>
[Collection("api")]
public class HrEmployeeTests : TestBase
{
    public HrEmployeeTests(ErpFactory f) : base(f) { }

    private static string Day(int offset) => DateTime.UtcNow.Date.AddDays(offset).ToString("yyyy-MM-dd");

    [Fact]
    public async Task Employee_profile_is_validated_and_linked_to_a_department()
    {
        var api = await NewTenantWithModulesAsync("hr");
        var dept = await api.Post("/departments", new { code = "D-SALES", nameAr = "المبيعات" });
        Assert.Equal(201, dept.Status);
        Assert.Equal(409, (await api.Post("/departments", new { code = "D-SALES", nameAr = "مكرر" })).Status);
        var deptId = dept.Data!["id"].S();
        var branch = await api.Post("/branches", new { code = "BR-HR", nameAr = "فرع الموارد", nameEn = "HR Branch" });
        Assert.Equal(201, branch.Status);
        var branchId = branch.Data!["id"].S();
        var manager = await api.Post("/employees", new { code = "E-MGR", nameAr = "المدير", hireDate = "2024-01-01", basicSalary = 8000 });
        Assert.Equal(201, manager.Status);
        var managerId = manager.Data!["id"].S();

        var created = await api.Post("/employees", new
        {
            code = "E1", nameAr = "أحمد", hireDate = "2025-01-01", basicSalary = 6000, departmentId = deptId, branchId, managerEmployeeId = managerId,
            idType = "iqama", nationalId = "2123456789", idExpiryDate = Day(400), nationality = "EG", phone = "0500000000",
            email = "ahmed@example.com", emergencyContactName = "محمد", emergencyContactRelationship = "أخ", emergencyContactPhone = "0500000001",
            maritalStatus = "married", workLocation = "الفرع الرئيسي", drivingLicenseNumber = "DL-1",
            medicalInsuranceProvider = "تأمين", medicalInsuranceNumber = "MI-1", workPermitNumber = "WP-1",
            iban = "sa03 8000 0000 6080 1016 7519", contractType = "fixed", contractEndDate = Day(700),
        });
        Assert.Equal(201, created.Status);
        Assert.Equal("SA0380000000608010167519", created.Data!["iban"].S()); // يُوحَّد: بلا فراغات وبأحرف كبيرة
        Assert.Equal("iqama", created.Data["idType"].S());
        Assert.Equal(deptId, created.Data["departmentId"].S());
        Assert.Equal(branchId, created.Data["branchId"].S());
        Assert.Equal(managerId, created.Data["managerEmployeeId"].S());
        Assert.Equal("محمد", created.Data["emergencyContactName"].S());
        Assert.Equal("أخ", created.Data["emergencyContactRelationship"].S());
        Assert.Equal("0500000001", created.Data["emergencyContactPhone"].S());
        Assert.Equal("married", created.Data["maritalStatus"].S());
        Assert.Equal("الفرع الرئيسي", created.Data["workLocation"].S());

        object Base(object extra) => Merge(new { code = "E2", nameAr = "موظف", hireDate = "2025-01-01", basicSalary = 3000 }, extra);
        Assert.Equal(400, (await api.Post("/employees", Base(new { contractType = "fixed" }))).Status);                       // بلا نهاية عقد
        Assert.Equal(400, (await api.Post("/employees", Base(new { contractEndDate = "2024-01-01" }))).Status);              // نهاية قبل البداية
        Assert.Equal(400, (await api.Post("/employees", Base(new { idType = "passport" }))).Status);
        Assert.Equal(400, (await api.Post("/employees", Base(new { maritalStatus = "unknown" }))).Status);
        Assert.Equal(400, (await api.Post("/employees", Base(new { email = "not-an-email" }))).Status);
        Assert.Equal(400, (await api.Post("/employees", Base(new { iban = "SA123" }))).Status);
        Assert.Equal(400, (await api.Post("/employees", Base(new { status = "terminated" }))).Status);                       // بلا تاريخ نهاية خدمة
        Assert.Equal(400, (await api.Post("/employees", Base(new { departmentId = Guid.NewGuid() }))).Status);
        Assert.Equal(400, (await api.Post("/employees", Base(new { branchId = Guid.NewGuid() }))).Status);
        Assert.Equal(400, (await api.Post("/employees", Base(new { managerEmployeeId = Guid.NewGuid() }))).Status);

        Assert.Equal(409, (await api.Delete($"/departments/{deptId}")).Status); // قسم له موظفون
        Assert.Equal(200, (await api.Delete($"/employees/{created.Data["id"].S()}")).Status);
        Assert.Equal(200, (await api.Delete($"/employees/{managerId}")).Status);
        Assert.Equal(200, (await api.Delete($"/departments/{deptId}")).Status);
    }

    [Fact]
    public async Task Expiring_documents_and_contracts_are_listed_nearest_first_for_active_employees_only()
    {
        var api = await NewTenantWithModulesAsync("hr");
        async Task<string> Add(string code, object extra, string status = "active")
        {
            var r = await api.Post("/employees", Merge(new { code, nameAr = "موظف " + code, hireDate = "2024-01-01", basicSalary = 3000, status }, extra));
            Assert.Equal(201, r.Status);
            return r.Data!["id"].S();
        }
        await Add("E1", new { idType = "iqama", idExpiryDate = Day(10), passportExpiryDate = Day(200) });   // الإقامة فقط ضمن 60 يوماً
        await Add("E2", new { idExpiryDate = Day(-5) });                                                    // منتهية: تظهر
        await Add("E3", new { contractType = "fixed", contractEndDate = Day(30), probationEndDate = Day(-3) }); // تجربة منتهية لا تظهر
        await Add("E4", new { idExpiryDate = Day(5) }, status: "inactive");                                 // غير نشط: لا يظهر
        await Add("E5", new { probationEndDate = Day(20) });
        await Add("E6", new { medicalInsuranceExpiryDate = Day(7), drivingLicenseExpiryDate = Day(15), workPermitExpiryDate = Day(25), visaType = "work", visaNumber = "V-1", visaExpiryDate = Day(12) });
        var e7 = await Add("E7", new { });
        var document = await api.Post($"/employees/{e7}/documents", new
        {
            type = "permit", name = "تصريح إضافي", number = "P-7", issueDate = Day(-20), expiryDate = Day(8), issuer = "الجهة المختصة",
        });
        Assert.Equal(200, document.Status);
        Assert.Equal("P-7", document.Data!["number"].S());
        var documentId = document.Data["id"].S();
        var upload = await UploadFileWithBodyAsync(api, $"/attachments/employee_document/{documentId}", "permit.pdf", SmallPdf);
        Assert.True(upload.Status == 200, upload.Body);
        var attachmentList = (await api.Get($"/attachments/employee_document/{documentId}")).Data!.AsArray();
        Assert.Single(attachmentList);
        Assert.Equal(400, (await api.Post($"/employees/{e7}/documents", new { type = "permit", name = "غير صالح", issueDate = Day(10), expiryDate = Day(9) })).Status);
        Assert.Equal(409, (await api.Delete($"/employees/{e7}")).Status);

        var alerts = (await api.Get("/employees/expiring?days=60")).Data!.AsArray();
        Assert.Equal(new[] { "E2:id", "E6:medical_insurance", "E7:employee_document", "E1:id", "E6:visa", "E6:driving_license", "E5:probation", "E6:work_permit", "E3:contract" },
            alerts.Select(a => $"{a!["employeeCode"].S()}:{a["type"].S()}").ToArray());
        Assert.Equal(-5, alerts[0]!["daysLeft"]!.GetValue<int>());
        Assert.Equal(7, alerts[1]!["daysLeft"]!.GetValue<int>());
        var deletedDocument = await api.Delete($"/employees/{e7}/documents/{documentId}");
        Assert.True(deletedDocument.Status == 200, deletedDocument.Body?.ToJsonString());
        Assert.Equal(404, (await api.Get($"/attachments/employee_document/{documentId}")).Status);
        Assert.Equal(200, (await api.Delete($"/employees/{e7}")).Status);

        // مدى أوسع يلتقط جواز E1
        var wide = (await api.Get("/employees/expiring?days=365")).Data!.AsArray();
        Assert.Contains(wide, a => a!["employeeCode"].S() == "E1" && a["type"].S() == "passport");
    }

    [Fact]
    public async Task Employee_documents_can_be_updated_with_length_limits_and_are_tenant_scoped()
    {
        var api = await NewTenantWithModulesAsync("hr");
        var employee = await api.Post("/employees", new { code = "DOC-1", nameAr = "موظف الوثائق", hireDate = "2024-01-01", basicSalary = 3000 });
        Assert.Equal(201, employee.Status);
        var employeeId = employee.Data!["id"].S();
        var document = await api.Post($"/employees/{employeeId}/documents", new { type = "permit", name = "تصريح", number = "P-1" });
        Assert.Equal(200, document.Status);
        var documentId = document.Data!["id"].S();

        var updated = await api.Put($"/employees/{employeeId}/documents/{documentId}", new
        {
            type = "permit", name = "تصريح محدث", number = "P-2", issuer = "الجهة المختصة", notes = "تحديث",
        });
        Assert.Equal(200, updated.Status);
        Assert.Equal("P-2", updated.Data!["number"].S());
        Assert.Equal(400, (await api.Put($"/employees/{employeeId}/documents/{documentId}", new
        {
            type = "permit", name = new string('x', 151),
        })).Status);

        var otherEmployee = await api.Post("/employees", new { code = "DOC-2", nameAr = "موظف آخر", hireDate = "2024-01-01", basicSalary = 3000 });
        Assert.Equal(201, otherEmployee.Status);
        var otherEmployeeId = otherEmployee.Data!["id"].S();
        Assert.Equal(404, (await api.Put($"/employees/{otherEmployeeId}/documents/{documentId}", new
        {
            type = "permit", name = "تصريح",
        })).Status);

        var otherTenant = await NewTenantWithModulesAsync("hr");
        Assert.Equal(404, (await otherTenant.Get($"/employees/{employeeId}/documents")).Status);
    }

    [Fact]
    public async Task Job_transactions_update_the_employee_and_preserve_the_change_history()
    {
        var api = await NewTenantWithModulesAsync("hr");
        var oldDepartment = await api.Post("/departments", new { code = "JOB-OLD", nameAr = "القسم السابق" });
        var newDepartment = await api.Post("/departments", new { code = "JOB-NEW", nameAr = "القسم الجديد" });
        Assert.Equal(201, oldDepartment.Status);
        Assert.Equal(201, newDepartment.Status);
        var oldDepartmentId = oldDepartment.Data!["id"].S();
        var newDepartmentId = newDepartment.Data!["id"].S();
        var employee = await api.Post("/employees", new
        {
            code = "JOB-1", nameAr = "موظف النقل", hireDate = "2024-01-01", basicSalary = 3000,
            departmentId = oldDepartmentId, jobTitle = "محاسب",
        });
        Assert.Equal(201, employee.Status);
        var employeeId = employee.Data!["id"].S();

        var transaction = await api.Post($"/employees/{employeeId}/job-transactions", new
        {
            type = "transfer", effectiveDate = Day(0), departmentId = newDepartmentId,
            branchId = (string?)null, managerEmployeeId = (string?)null, jobTitle = "محاسب أول",
            reason = "إعادة تنظيم",
        });
        Assert.Equal(200, transaction.Status);
        Assert.Equal("القسم السابق", transaction.Data!["previousDepartment"].S());
        Assert.Equal("القسم الجديد", transaction.Data["department"].S());
        Assert.Equal("محاسب", transaction.Data["previousJobTitle"].S());
        Assert.Equal("محاسب أول", transaction.Data["jobTitle"].S());

        var updatedEmployee = await api.Get($"/employees/{employeeId}");
        Assert.Equal(newDepartmentId, updatedEmployee.Data!["departmentId"].S());
        Assert.Equal("محاسب أول", updatedEmployee.Data["jobTitle"].S());
        var history = await api.Get($"/employees/{employeeId}/job-transactions");
        Assert.Single(history.Data!.AsArray());
        Assert.Equal(400, (await api.Post($"/employees/{employeeId}/job-transactions", new
        {
            type = "promotion", effectiveDate = Day(0), departmentId = newDepartmentId,
            branchId = (string?)null, managerEmployeeId = (string?)null, jobTitle = "محاسب أول", reason = "بلا تغيير",
        })).Status);

        var bypass = (System.Text.Json.Nodes.JsonObject)updatedEmployee.Data!.DeepClone();
        bypass["departmentId"] = oldDepartmentId;
        Assert.Equal(400, (await api.Put($"/employees/{employeeId}", bypass)).Status);
        var otherTenant = await NewTenantWithModulesAsync("hr");
        Assert.Equal(404, (await otherTenant.Get($"/employees/{employeeId}/job-transactions")).Status);
    }

    [Fact]
    public async Task Employee_custody_is_issued_returned_and_kept_as_history()
    {
        var api = await NewTenantWithModulesAsync("hr");
        async Task<string> AddEmployee(string code)
        {
            var response = await api.Post("/employees", new { code, nameAr = "موظف " + code, hireDate = "2024-01-01", basicSalary = 3000 });
            Assert.Equal(201, response.Status);
            return response.Data!["id"].S();
        }

        var employeeId = await AddEmployee("CUST-1");
        var otherEmployeeId = await AddEmployee("CUST-2");
        var issued = await api.Post($"/employees/{employeeId}/custody", new
        {
            type = "laptop", name = "حاسب محمول", serialNumber = "SN-001",
            issuedAt = Day(0), conditionAtIssue = "جديد", notes = "تسليم لموظف جديد",
        });
        Assert.Equal(200, issued.Status);
        var custodyId = issued.Data!["id"].S();
        Assert.Equal(409, (await api.Post($"/employees/{otherEmployeeId}/custody", new
        {
            type = "laptop", name = "حاسب آخر", serialNumber = "SN-001", issuedAt = Day(0),
        })).Status);

        var returned = await api.Post($"/employees/{employeeId}/custody/{custodyId}/return", new
        {
            returnedAt = Day(0), conditionAtReturn = "سليم",
        });
        Assert.Equal(200, returned.Status);
        Assert.Equal("returned", returned.Data!["status"].S());
        Assert.Equal("سليم", returned.Data["conditionAtReturn"].S());
        Assert.Equal(409, (await api.Post($"/employees/{employeeId}/custody/{custodyId}/return", new
        {
            returnedAt = Day(0),
        })).Status);

        var reissued = await api.Post($"/employees/{otherEmployeeId}/custody", new
        {
            type = "laptop", name = "حاسب محمول", serialNumber = "SN-001", issuedAt = Day(0),
        });
        Assert.Equal(200, reissued.Status);
        Assert.Equal(409, (await api.Delete($"/employees/{employeeId}")).Status);
        var history = await api.Get($"/employees/{employeeId}/custody");
        Assert.Single(history.Data!.AsArray());
    }

    [Fact]
    public async Task Company_vehicle_assignment_tracks_odometer_returns_and_expiry_alerts()
    {
        var api = await NewTenantWithModulesAsync("hr");
        async Task<string> AddEmployee(string code)
        {
            var response = await api.Post("/employees", new { code, nameAr = "موظف " + code, hireDate = "2024-01-01", basicSalary = 3000 });
            Assert.Equal(201, response.Status);
            return response.Data!["id"].S();
        }

        var employeeId = await AddEmployee("CAR-1");
        var otherEmployeeId = await AddEmployee("CAR-2");
        var assignment = await api.Post($"/employees/{employeeId}/vehicles", new
        {
            plateNumber = "ab 123", make = "Toyota", model = "Camry", year = DateTime.UtcNow.Year,
            vin = "1HGCM82633A004352", assignedAt = Day(0), odometerAtAssignment = 12000,
            registrationExpiryDate = Day(2), insuranceExpiryDate = Day(20),
        });
        Assert.Equal(200, assignment.Status);
        Assert.Equal("AB123", assignment.Data!["plateNumber"].S());
        var assignmentId = assignment.Data["id"].S();
        Assert.Equal(409, (await api.Post($"/employees/{otherEmployeeId}/vehicles", new
        {
            plateNumber = "AB123", make = "Toyota", model = "Camry", assignedAt = Day(0), odometerAtAssignment = 12000,
        })).Status);
        var alerts = (await api.Get("/employees/expiring?days=60")).Data!.AsArray();
        Assert.Contains(alerts, a => a!["employeeCode"].S() == "CAR-1" && a["type"].S() == "vehicle_registration");
        Assert.Contains(alerts, a => a!["employeeCode"].S() == "CAR-1" && a["type"].S() == "vehicle_insurance");

        Assert.Equal(400, (await api.Post($"/employees/{employeeId}/vehicles/{assignmentId}/return", new
        {
            returnedAt = Day(0), odometerAtReturn = 11999,
        })).Status);
        var returned = await api.Post($"/employees/{employeeId}/vehicles/{assignmentId}/return", new
        {
            returnedAt = Day(0), odometerAtReturn = 12500,
        });
        Assert.Equal(200, returned.Status);
        Assert.Equal(12500, returned.Data!["odometerAtReturn"].GetValue<decimal>());
        Assert.Equal(409, (await api.Post($"/employees/{employeeId}/vehicles/{assignmentId}/return", new
        {
            returnedAt = Day(0), odometerAtReturn = 12500,
        })).Status);
        Assert.Equal(200, (await api.Post($"/employees/{otherEmployeeId}/vehicles", new
        {
            plateNumber = "AB123", make = "Toyota", model = "Camry", assignedAt = Day(0), odometerAtAssignment = 12500,
        })).Status);
        Assert.Equal(409, (await api.Delete($"/employees/{employeeId}")).Status);
    }

    [Fact]
    public async Task Dated_compensation_drives_payroll_and_employee_salary_edits_require_history()
    {
        var api = await NewTenantWithModulesAsync("hr");
        var created = await api.Post("/employees", new
        {
            code = "PAY-HISTORY", nameAr = "موظف التعويض", hireDate = "2024-01-01", basicSalary = 3000,
            housingAllowance = 500, employeeGosiRate = 10, employerGosiRate = 15,
        });
        Assert.Equal(201, created.Status);
        var employeeId = created.Data!["id"].S();
        var history = await api.Get($"/employees/{employeeId}/compensation");
        Assert.Single(history.Data!.AsArray());
        Assert.Equal("initial_hire", history.Data[0]!["reason"].S());

        var profile = (System.Text.Json.Nodes.JsonObject)(await api.Get($"/employees/{employeeId}")).Data!.DeepClone();
        profile["basicSalary"] = 4000;
        Assert.Equal(400, (await api.Put($"/employees/{employeeId}", profile)).Status);

        var now = DateTime.UtcNow.Date;
        var priorMonth = new DateTime(now.Year, now.Month, 1).AddMonths(-1);
        var effectiveFrom = priorMonth.ToString("yyyy-MM-dd");
        var compensation = await api.Post($"/employees/{employeeId}/compensation", new
        {
            effectiveFrom, basicSalary = 5000, housingAllowance = 1000, transportAllowance = 300, otherAllowances = 100,
            recurringDeductions = 300, employeeGosiRate = 10, employerGosiRate = 15, reason = "مراجعة سنوية",
        });
        Assert.Equal(200, compensation.Status);
        Assert.Equal(2, (await api.Get($"/employees/{employeeId}/compensation")).Data!.AsArray().Count);

        var priorPayroll = await api.Post("/payroll/preview", new { period = priorMonth.ToString("yyyy-MM") });
        Assert.Equal(200, priorPayroll.Status);
        var priorLine = priorPayroll.Data!["lines"]![0]!;
        Assert.Equal(5000, priorLine["basicSalary"].D());
        Assert.Equal(300, priorLine["recurringDeductions"].D());
        Assert.Equal(300, priorLine["deductions"].D());
        Assert.Equal(600, priorLine["employeeGosi"].D());
        Assert.Equal(900, priorLine["employerGosi"].D());
        Assert.Equal(5500, priorLine["net"].D());

        var nextMonth = new DateTime(now.Year, now.Month, 1).AddMonths(1);
        var futureCompensation = await api.Post($"/employees/{employeeId}/compensation", new
        {
            effectiveFrom = nextMonth.ToString("yyyy-MM-dd"), basicSalary = 7000, housingAllowance = 1000,
            transportAllowance = 300, otherAllowances = 100, recurringDeductions = 0,
            employeeGosiRate = 10, employerGosiRate = 15, reason = "ترقية مؤجلة",
        });
        Assert.Equal(200, futureCompensation.Status);

        var futurePayroll = await api.Post("/payroll/preview", new { period = nextMonth.ToString("yyyy-MM") });
        Assert.Equal(200, futurePayroll.Status);
        Assert.Equal(7000, futurePayroll.Data!["lines"]![0]!["basicSalary"].D());
    }

    [Fact]
    public async Task Summary_counts_headcount_saudization_and_monthly_cost_for_active_employees()
    {
        var api = await NewTenantWithModulesAsync("hr");
        var dept = (await api.Post("/departments", new { code = "D1", nameAr = "الإدارة" })).Data!["id"].S();
        await api.Post("/employees", new { code = "E1", nameAr = "سعودي", hireDate = "2024-01-01", basicSalary = 8000, housingAllowance = 2000, employerGosiRate = 11.75, departmentId = dept });
        await api.Post("/employees", new { code = "E2", nameAr = "مقيم", hireDate = "2024-01-01", basicSalary = 4000, transportAllowance = 500, idType = "iqama", employerGosiRate = 2 });
        await api.Post("/employees", new { code = "E3", nameAr = "منتهٍ", hireDate = "2024-01-01", basicSalary = 9000, status = "terminated", terminationDate = "2025-06-30" });

        var s = (await api.Get("/employees/summary")).Data!;
        Assert.Equal(2, s["activeCount"]!.GetValue<int>());
        Assert.Equal(1, s["terminatedCount"]!.GetValue<int>());
        Assert.Equal(1, s["saudiCount"]!.GetValue<int>());
        Assert.Equal(50, s["saudizationPercent"].D());
        Assert.Equal(14500, s["monthlyGross"].D());          // 10000 + 4500
        Assert.Equal(1255, s["monthlyEmployerGosi"].D());    // 11.75% × 10000 + 2% × 4000
        var departments = s["departments"]!.AsArray();
        Assert.Equal(2, departments.Count);
        Assert.Contains(departments, d => d!["departmentName"]?.GetValue<string>() == "الإدارة" && d["count"]!.GetValue<int>() == 1);

        // المنتهية خدمته لا يدخل مسير الرواتب
        var preview = (await api.Post("/payroll/preview", new { period = DateTime.UtcNow.AddMonths(-1).ToString("yyyy-MM") })).Data!;
        Assert.Equal(2, preview["lines"]!.AsArray().Count);
    }

    [Fact]
    public async Task Hr_endpoints_require_authentication_and_are_isolated_per_tenant()
    {
        var first = await NewTenantWithModulesAsync("hr");
        await first.Post("/employees", new { code = "E1", nameAr = "موظف", hireDate = "2024-01-01", basicSalary = 3000, idExpiryDate = Day(3) });
        var second = await NewTenantWithModulesAsync("hr");

        Assert.Empty((await second.Get("/employees/expiring")).Data!.AsArray());
        Assert.Equal(0, (await second.Get("/employees/summary")).Data!["activeCount"]!.GetValue<int>());
        Assert.Equal(0, (await second.Get("/employees/load?requireTotalCount=true")).Body!["totalCount"]!.GetValue<int>());

        var anonymous = new Client(NewHttp());
        Assert.Equal(401, (await anonymous.Get("/employees/summary")).Status);
        Assert.Equal(401, (await anonymous.Get("/departments")).Status);
    }

    /// <summary>يدمج خصائص كائنين مجهولين في جسم طلب واحد (الثاني يغلب).</summary>
    private static JsonObject Merge(object a, object b)
    {
        var result = System.Text.Json.JsonSerializer.SerializeToNode(a)!.AsObject();
        foreach (var (key, value) in System.Text.Json.JsonSerializer.SerializeToNode(b)!.AsObject().ToList())
            result[key] = value?.DeepClone();
        return result;
    }
}
