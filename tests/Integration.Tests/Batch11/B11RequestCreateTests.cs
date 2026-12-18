using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch11.B11Url;

namespace Integration.Tests.Batch11;

/// <summary>IT_B11_108–132, 167 — tạo đơn.</summary>
public sealed class B11RequestCreateTests(ITestOutputHelper output) : B11TestBase(output)
{
    protected override async Task OnSeededAsync(Integration.Tests.Seed.TestDataSeeder seeder)
    {
        await base.OnSeededAsync(seeder);
        var line = B.Od1Lines[0].OrderLineId;
        if (!await Db.OrderLineTeams.AnyAsync(x => x.OrderLineId == line && x.SewingTeamId == TS))
        {
            Db.OrderLineTeams.Add(new OrderLineTeam { OrderLineId = line, SewingTeamId = TS, AssignedAt = Clock.Now });
            await Db.SaveChangesAsync();
        }
    }

    private static Dictionary<string, object?> Body(string type, params object[] lines) => new()
    {
        ["requestType"] = type, ["title"] = "Thay kim máy 12", ["content"] = "Máy 12 gãy kim", ["lines"] = lines.Length > 0 ? lines : null,
    };

    private static Dictionary<string, object?> Spare() => Body("SpareParts", new { itemDescription = "Kim DBx1 #14", quantity = 20 });

    private Dictionary<string, object?> Requisition(params object[] lines)
    {
        var body = Body("MaterialRequisition", lines);
        body["orderId"] = B.Od1.OrderId;
        return body;
    }

    private async Task<Request> CreatedBy(int employeeId) => (await RequestsBy(employeeId)).Should().ContainSingle().Subject;

    [Fact]
    public async Task IT_B11_108_Types()
    {
        var r = await Read("ele", ReqUrl + "/types");
        var types = r.Items().Select(e => B1Json.Str(e, "requestType")).ToList();
        types.Should().Contain(["SpareParts", "NewMachine", "MachineSupplies", "Other"]).And.NotContain("MaterialRequisition");
    }

    [Fact]
    public async Task IT_B11_109_Create_Spare_Parts()
    {
        var audit = await LastAuditAsync();
        var r = Ok(await Post("ele", ReqUrl, Spare()));
        var row = await CreatedBy(K.Ele.EmployeeId);
        r.Body.Should().NotBeNullOrEmpty();
        row.RequestCode.Should().NotBeNullOrEmpty();
        (row.RequestTypeCode, row.Status).Should().Be(("SPARE_PARTS", "PENDING_APPROVAL"));
        row.RowVer.Should().NotBeNullOrEmpty();
        (await Q(db => db.RequestLines.Where(x => x.RequestId == row.RequestId).Select(x => x.Quantity).ToListAsync())).Should().Equal(20m);
        // Đặc tả mới (D18): tạo đơn xin vật tư không ghi AuditLog INSERT.
        (await AuditedAfter(audit)).Should().BeFalse();
    }

    [Fact]
    public Task IT_B11_110_Worker_Cannot_Create_Spare_Parts() => Reject("w1", P, ReqUrl, Spare(), "403", "400");

    [Fact]
    public async Task IT_B11_111_Machine_Repair_Needs_No_Approval()
    {
        Ok(await Post("tl_s", ReqUrl, Body("MachineRepair")));
        (await CreatedBy(S0.Tl1.EmployeeId)).Status.Should().Be("PENDING_PROCESSING");
    }

    [Theory]
    [InlineData("IT_B11_112", "tl_c", "ReplacementCutting")]
    [InlineData("IT_B11_113", "tl_s", "DefectiveMaterial")]
    [InlineData("IT_B11_114", "mgr", "ShortDelivery")]
    public Task Type_Not_Allowed(string caseId, string who, string type)
    {
        _ = caseId;
        return Reject(who, P, ReqUrl, Body(type), "403", "400");
    }

    private async Task<Request> OtherAsync(string who, string? handler, int creator)
    {
        var body = Body("Other");
        body["handlerRole"] = handler;
        Ok(await Post(who, ReqUrl, body));
        return await CreatedBy(creator);
    }

    [Fact]
    public async Task IT_B11_115_Other_To_Accountant()
    {
        var row = await OtherAsync("w1", "Accountant", W1);
        (row.RequestTypeCode, row.HandlerRoleCode, row.HandlerTeamId, row.Status).Should().Be(("OTHER", "ACCOUNTANT", (int?)null, "PENDING_APPROVAL"));
    }

    [Fact]
    public async Task IT_B11_116_Other_To_Team_Leader()
    {
        var row = await OtherAsync("w1", "TeamLeader", W1);
        (row.HandlerRoleCode, row.HandlerTeamId).Should().Be(("TEAM_LEADER", (int?)TS));
    }

    [Theory]
    [InlineData("IT_B11_117", "acc", "TeamLeader", null)]
    [InlineData("IT_B11_118", "w1", null, null)]
    [InlineData("IT_B11_119", "w1", "Electrician", "409")]
    public Task Other_Bad_Handler(string caseId, string who, string? handler, string? alt)
    {
        _ = caseId;
        var body = Body("Other");
        body["handlerRole"] = handler;
        return Reject(who, P, ReqUrl, body, alt is null ? ["400"] : ["400", alt]);
    }

    [Fact]
    public async Task IT_B11_120_Handler_On_Typed_Request()
    {
        var body = Spare();
        body["handlerRole"] = "Manager";
        var r = await Post("ele", ReqUrl, body);
        Expect(r, "200", "400");
        if (r.Code == 200) (await CreatedBy(K.Ele.EmployeeId)).HandlerRoleCode.Should().BeNull();
    }

    [Theory]
    [InlineData("IT_B11_121", "SPARE_PARTS")]
    [InlineData("IT_B11_122", "Spaceship")]
    public async Task Bad_Type(string caseId, string type)
    {
        var body = Spare();
        body["requestType"] = type;
        if (caseId == "IT_B11_121")
        {
            // Mã loại đơn dạng HOA được chấp nhận.
            var count = await Q(db => db.Requests.CountAsync(x => x.RequestTypeCode == "SPARE_PARTS"));
            Ok(await Post("ele", ReqUrl, body));
            (await Q(db => db.Requests.CountAsync(x => x.RequestTypeCode == "SPARE_PARTS"))).Should().Be(count + 1);
            return;
        }
        await Reject("ele", P, ReqUrl, body, "400");
    }

    [Theory]
    [InlineData("IT_B11_123", "title", 201)]
    [InlineData("IT_B11_124", "content", 2001)]
    public Task Text_Too_Long(string caseId, string field, int length)
    {
        _ = caseId;
        var body = Spare();
        body[field] = Str(length);
        return Reject("ele", P, ReqUrl, body, "400");
    }

    [Fact]
    public async Task IT_B11_125_Content_2000()
    {
        var body = Spare();
        body["content"] = Str(2000);
        Ok(await Post("ele", ReqUrl, body));
        (await CreatedBy(K.Ele.EmployeeId)).Content.Should().HaveLength(2000);
    }

    [Fact]
    public Task IT_B11_126_Material_And_OrderLine() => Reject("tl_s", P, ReqUrl,
        Requisition(new { materialId = B.Ma1.MaterialId, orderLineId = B.Od1Lines[0].OrderLineId, quantity = 5 }), "409:COMMON_CONSTRAINT_VIOLATION");

    [Fact]
    public Task IT_B11_127_Line_Without_Item() => Reject("tl_s", P, ReqUrl, Requisition(new { quantity = 5 }), "400", "409");

    [Fact]
    public Task IT_B11_128_Zero_Quantity() => Reject("tl_s", P, ReqUrl, Requisition(new { materialId = B.Ma1.MaterialId, quantity = 0 }), "400", "409");

    [Fact]
    public Task IT_B11_129_Description_Too_Long() => Reject("tl_s", P, ReqUrl, Requisition(new { itemDescription = Str(301), quantity = 1 }), "400");

    [Fact]
    public Task IT_B11_130_Above_Available() => Reject("tl_s", P, ReqUrl, Requisition(new { materialId = B.Ma1.MaterialId, quantity = 51 }), "400");

    [Fact]
    public async Task IT_B11_131_Defect_Already_Requested()
    {
        var defect = new DefectRecord
        {
            DefectCode = "LOI-B11-" + Guid.NewGuid().ToString("N")[..8], WorkDate = T, ShiftCode = "MORNING", SewingTeamId = TS, OrderLineId = B.Od1Lines[0].OrderLineId,
            ResponsibleWorkerId = W1, DefectType = "QC_LOSS", Quantity = 1, DefectReasonCode = "TORN", EditDeadline = Clock.Now.AddDays(1), Status = "RECORDED",
            RecordedBy = S0.Tl1.EmployeeId, RecordedAt = Clock.Now,
        };
        Db.DefectRecords.Add(defect);
        await Db.SaveChangesAsync();
        await Seeder.Request11Async("DEFECTIVE_MATERIAL", "PENDING_APPROVAL", S0.Tl2.EmployeeId, S0.TCut01.TeamId, defectRecordId: defect.DefectRecordId);
        var body = Body("DefectiveMaterial", new { materialId = B.Ma1.MaterialId, quantity = 1 });
        body["defectRecordId"] = defect.DefectRecordId;
        body["orderId"] = B.Od1.OrderId;
        await Reject("tl_c", P, ReqUrl, body, "409:COMMON_DUPLICATE");
    }

    [Fact]
    public Task IT_B11_132_Rollback_On_Unknown_Material() => Deny("tl_s", P, ReqUrl,
        Requisition(new { materialId = B.Ma1.MaterialId, quantity = 5 }, new { materialId = 999999, quantity = 1 }), 400, 404, 409);

    [Fact]
    public Task IT_B11_167_Anonymous_Create() => Rbac("anonymous", P, ReqUrl, Spare(), 401);
}
