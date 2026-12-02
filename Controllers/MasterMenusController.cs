using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Interfaces;
using galaxy_api.OpenApi;
using galaxy_api.Resources;
using Microsoft.AspNetCore.Mvc;

using galaxy_api.Authorization;

namespace galaxy_api.Controllers;

[Route("master-menus")]
public class MasterMenusController(IMasterMenusService menuService) : ApiController
{
    private const string Resource = MessageKeys.MasterMenu;

    // เมนูทั้งหมดเป็น tree (เมนูย่อยอยู่ใน children เรียงตาม sortOrder)
    [HttpGet]
    [HasPermission("menu:read")]
    public async Task<ActionResult<ApiResponse<List<MasterMenusResponse>>>> GetMenus(CancellationToken ct) =>
        Success(await menuService.GetMenusAsync(ct));

    [HttpGet("{id:guid}")]
    [HasPermission("menu:read")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound))]
    public async Task<ActionResult<ApiResponse<MasterMenusDetailResponse>>> GetMenuById(Guid id, CancellationToken ct)
    {
        var result = await menuService.GetMenuByIdAsync(id, ct);
        return Respond(result, Resource);
    }

    [HttpPost]
    [HasPermission("menu:create")]
    [ApiErrors(Resource, nameof(ErrorStatus.AlreadyExists))]
    public async Task<ActionResult<ApiResponse<MasterMenusDetailResponse>>> CreateMenu(CreateMasterMenuRequest request, CancellationToken ct)
    {
        var result = await menuService.CreateMenuAsync(request, ct);
        return RespondCreated(result, Resource);
    }

    [HttpPut("{id:guid}")]
    [HasPermission("menu:update")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound), nameof(ErrorStatus.AlreadyExists))]
    public async Task<ActionResult<ApiResponse<MasterMenusDetailResponse>>> UpdateMenu(Guid id, UpdateMasterMenuRequest request, CancellationToken ct)
    {
        var result = await menuService.UpdateMenuAsync(id, request, ct);
        return RespondUpdated(result, Resource);
    }

    [HttpDelete("{id:guid}")]
    [HasPermission("menu:delete")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound), nameof(ErrorStatus.InUse))]
    public async Task<ActionResult<ApiResponse<MasterMenuItem>>> DeleteMenu(Guid id, CancellationToken ct)
    {
        var result = await menuService.DeleteMenuAsync(id, ct);
        return RespondDeleted(result, Resource);
    }
}
