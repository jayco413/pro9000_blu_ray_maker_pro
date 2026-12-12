using System.Data.Common;
using Dapper;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// Stores menus (table <c>menu</c>, guarded by <c>row_version</c>), their pages (<c>menu_page</c>) and elements
    /// (<c>menu_element</c>).
    /// </summary>
    public sealed class MenuRepository : StudioRepositoryBase
    {
        internal const string Columns =
            "menu_id, project_id, menu_name, menu_kind, background_asset_id, music_asset_id, loop_duration_ms, settings::text AS settings, "
            + "row_version, created_by, created_date, modified_by, modified_date";

        internal const string PageColumns =
            "menu_page_id, menu_id, page_number, page_name, background_asset_id, default_element_id, settings::text AS settings, "
            + "created_by, created_date, modified_by, modified_date";

        internal const string ElementColumns =
            "menu_element_id, menu_page_id, element_kind, element_name, x, y, width, height, z_order, label_text, style::text AS style, "
            + "normal_asset_id, selected_asset_id, activated_asset_id, up_element_id, down_element_id, left_element_id, right_element_id, "
            + "action::text AS action, is_auto_action, created_by, created_date, modified_by, modified_date";

        /// <summary>Creates the repository.</summary>
        public MenuRepository(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>Adds a menu. An empty id lets the database generate it.</summary>
        public async Task<Menu> AddMenuAsync(Menu menu, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await InsertMenuAsync(connection, null, menu, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Lists a project's menus by name.</summary>
        public Task<List<Menu>> ListMenusAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QueryAsync($"SELECT {Columns} FROM menu WHERE project_id = @ProjectId ORDER BY menu_name", new { ProjectId = projectId }, MapMenu, cancellationToken);
        }

        /// <summary>Saves a changed menu if unchanged since its <see cref="Menu.RowVersion"/>.</summary>
        /// <exception cref="ConcurrencyConflictException">Someone else changed it.</exception>
        public async Task<Menu> UpdateMenuAsync(Menu menu, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(menu);
            Menu? updated = await QuerySingleOrDefaultAsync(
                "UPDATE menu SET menu_name = @MenuName, menu_kind = @MenuKind, background_asset_id = @BackgroundAssetId, "
                + "music_asset_id = @MusicAssetId, loop_duration_ms = @LoopDurationMs, settings = CAST(@SettingsJson AS jsonb) "
                + $"WHERE menu_id = @MenuId AND row_version = @RowVersion RETURNING {Columns}",
                MenuParameters(menu),
                MapMenu,
                cancellationToken).ConfigureAwait(false);
            if (updated is null)
            {
                await ThrowConflictOrNotFoundAsync("menu", "menu_id", menu.MenuId, menu.RowVersion, cancellationToken).ConfigureAwait(false);
            }

            return updated!;
        }

        /// <summary>Finds a menu by id.</summary>
        public Task<Menu?> GetMenuAsync(Guid menuId, CancellationToken cancellationToken)
        {
            return QuerySingleOrDefaultAsync($"SELECT {Columns} FROM menu WHERE menu_id = @MenuId", new { MenuId = menuId }, MapMenu, cancellationToken);
        }

        /// <summary>
        /// Deletes a menu with its pages and elements (cascade), if unchanged since <paramref name="rowVersion"/>. In the same
        /// transaction the project's first-play and top-menu references to it are cleared (those foreign keys have no cascade).
        /// </summary>
        /// <exception cref="ConcurrencyConflictException">Someone else changed the menu.</exception>
        /// <exception cref="StudioRecordNotFoundException">The menu no longer exists.</exception>
        public async Task DeleteMenuAsync(Guid menuId, int rowVersion, CancellationToken cancellationToken)
        {
            int deleted;
            await using (DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            await using (DbTransaction transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false))
            {
                deleted = await connection.ExecuteAsync(new CommandDefinition(
                    "DELETE FROM menu WHERE menu_id = @MenuId AND row_version = @RowVersion", new { MenuId = menuId, RowVersion = rowVersion }, transaction, cancellationToken: cancellationToken))
                    .ConfigureAwait(false);
                if (deleted > 0)
                {
                    await connection.ExecuteAsync(new CommandDefinition(
                        "UPDATE project SET first_play_menu_id = CASE WHEN first_play_menu_id = @MenuId THEN NULL ELSE first_play_menu_id END, "
                        + "top_menu_id = CASE WHEN top_menu_id = @MenuId THEN NULL ELSE top_menu_id END "
                        + "WHERE first_play_menu_id = @MenuId OR top_menu_id = @MenuId",
                        new { MenuId = menuId },
                        transaction,
                        cancellationToken: cancellationToken)).ConfigureAwait(false);
                    await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                }
            }

            if (deleted == 0)
            {
                await ThrowConflictOrNotFoundAsync("menu", "menu_id", menuId, rowVersion, cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>Adds a page. An empty id lets the database generate it.</summary>
        public async Task<MenuPage> AddPageAsync(MenuPage page, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await InsertPageAsync(connection, null, page, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Lists the pages of every menu of a project.</summary>
        public Task<List<MenuPage>> ListPagesForProjectAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {PageColumns} FROM menu_page WHERE menu_id IN (SELECT menu_id FROM menu WHERE project_id = @ProjectId) ORDER BY menu_id, page_number",
                new { ProjectId = projectId },
                MapPage,
                cancellationToken);
        }

        /// <summary>Sets the button selected when a page opens.</summary>
        public async Task<MenuPage> SetDefaultElementAsync(Guid menuPageId, Guid? menuElementId, CancellationToken cancellationToken)
        {
            return await QuerySingleOrDefaultAsync(
                $"UPDATE menu_page SET default_element_id = @ElementId WHERE menu_page_id = @PageId RETURNING {PageColumns}",
                new { PageId = menuPageId, ElementId = menuElementId },
                MapPage,
                cancellationToken).ConfigureAwait(false)
                ?? throw new StudioRecordNotFoundException($"The menu page {menuPageId} does not exist.");
        }

        /// <summary>Finds a page by id.</summary>
        public Task<MenuPage?> GetPageAsync(Guid menuPageId, CancellationToken cancellationToken)
        {
            return QuerySingleOrDefaultAsync($"SELECT {PageColumns} FROM menu_page WHERE menu_page_id = @PageId", new { PageId = menuPageId }, MapPage, cancellationToken);
        }

        /// <summary>Lists a menu's pages by number.</summary>
        public Task<List<MenuPage>> ListPagesAsync(Guid menuId, CancellationToken cancellationToken)
        {
            return QueryAsync($"SELECT {PageColumns} FROM menu_page WHERE menu_id = @MenuId ORDER BY page_number", new { MenuId = menuId }, MapPage, cancellationToken);
        }

        /// <summary>
        /// Saves a changed page (number, name, background, default element, settings). The owning menu does not change.
        /// </summary>
        /// <exception cref="StudioRecordNotFoundException">The page does not exist.</exception>
        public async Task<MenuPage> UpdatePageAsync(MenuPage page, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(page);
            return await QuerySingleOrDefaultAsync(
                "UPDATE menu_page SET page_number = @PageNumber, page_name = @PageName, background_asset_id = @BackgroundAssetId, "
                + "default_element_id = @DefaultElementId, settings = CAST(@SettingsJson AS jsonb) "
                + $"WHERE menu_page_id = @MenuPageId RETURNING {PageColumns}",
                new { page.MenuPageId, page.PageNumber, page.PageName, page.BackgroundAssetId, page.DefaultElementId, page.SettingsJson },
                MapPage,
                cancellationToken).ConfigureAwait(false)
                ?? throw new StudioRecordNotFoundException($"The menu page {page.MenuPageId} does not exist.");
        }

        /// <summary>
        /// Deletes a page and its elements (cascade). Neighbor links never cross pages, so nothing else refers to them.
        /// </summary>
        /// <exception cref="StudioRecordNotFoundException">The page does not exist.</exception>
        public async Task DeletePageAsync(Guid menuPageId, CancellationToken cancellationToken)
        {
            if (await ExecuteAsync("DELETE FROM menu_page WHERE menu_page_id = @PageId", new { PageId = menuPageId }, cancellationToken).ConfigureAwait(false) == 0)
            {
                throw new StudioRecordNotFoundException($"The menu page {menuPageId} does not exist.");
            }
        }

        /// <summary>Finds an element by id.</summary>
        public Task<MenuElement?> GetElementAsync(Guid menuElementId, CancellationToken cancellationToken)
        {
            return QuerySingleOrDefaultAsync($"SELECT {ElementColumns} FROM menu_element WHERE menu_element_id = @ElementId", new { ElementId = menuElementId }, MapElement, cancellationToken);
        }

        /// <summary>Lists a page's elements by stacking order, then name.</summary>
        public Task<List<MenuElement>> ListElementsAsync(Guid menuPageId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {ElementColumns} FROM menu_element WHERE menu_page_id = @PageId ORDER BY z_order, element_name",
                new { PageId = menuPageId },
                MapElement,
                cancellationToken);
        }

        /// <summary>Saves a changed element (everything except the owning page).</summary>
        /// <exception cref="StudioRecordNotFoundException">The element does not exist.</exception>
        public async Task<MenuElement> UpdateElementAsync(MenuElement element, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(element);
            return await QuerySingleOrDefaultAsync(
                "UPDATE menu_element SET element_kind = @ElementKind, element_name = @ElementName, x = @X, y = @Y, width = @Width, height = @Height, "
                + "z_order = @ZOrder, label_text = @LabelText, style = CAST(@StyleJson AS jsonb), normal_asset_id = @NormalAssetId, "
                + "selected_asset_id = @SelectedAssetId, activated_asset_id = @ActivatedAssetId, up_element_id = @UpElementId, "
                + "down_element_id = @DownElementId, left_element_id = @LeftElementId, right_element_id = @RightElementId, "
                + "action = CAST(@ActionJson AS jsonb), is_auto_action = @IsAutoAction "
                + $"WHERE menu_element_id = @MenuElementId RETURNING {ElementColumns}",
                new
                {
                    element.MenuElementId,
                    ElementKind = StudioEnumNames.ToName(element.ElementKind),
                    element.ElementName,
                    element.X,
                    element.Y,
                    element.Width,
                    element.Height,
                    element.ZOrder,
                    element.LabelText,
                    element.StyleJson,
                    element.NormalAssetId,
                    element.SelectedAssetId,
                    element.ActivatedAssetId,
                    element.UpElementId,
                    element.DownElementId,
                    element.LeftElementId,
                    element.RightElementId,
                    element.ActionJson,
                    element.IsAutoAction,
                },
                MapElement,
                cancellationToken).ConfigureAwait(false)
                ?? throw new StudioRecordNotFoundException($"The menu element {element.MenuElementId} does not exist.");
        }

        /// <summary>
        /// Deletes an element. In the same transaction the page's default selection and every neighbor link (up, down, left,
        /// right) that pointed at it are cleared; the neighbor columns have no foreign key, so this keeps them from dangling.
        /// </summary>
        /// <exception cref="StudioRecordNotFoundException">The element does not exist.</exception>
        public async Task DeleteElementAsync(Guid menuElementId, CancellationToken cancellationToken)
        {
            int deleted;
            await using (DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            await using (DbTransaction transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false))
            {
                object parameters = new { ElementId = menuElementId };
                await connection.ExecuteAsync(new CommandDefinition(
                    "UPDATE menu_page SET default_element_id = NULL WHERE default_element_id = @ElementId", parameters, transaction, cancellationToken: cancellationToken))
                    .ConfigureAwait(false);
                await connection.ExecuteAsync(new CommandDefinition(
                    "UPDATE menu_element SET "
                    + "up_element_id = CASE WHEN up_element_id = @ElementId THEN NULL ELSE up_element_id END, "
                    + "down_element_id = CASE WHEN down_element_id = @ElementId THEN NULL ELSE down_element_id END, "
                    + "left_element_id = CASE WHEN left_element_id = @ElementId THEN NULL ELSE left_element_id END, "
                    + "right_element_id = CASE WHEN right_element_id = @ElementId THEN NULL ELSE right_element_id END "
                    + "WHERE up_element_id = @ElementId OR down_element_id = @ElementId OR left_element_id = @ElementId OR right_element_id = @ElementId",
                    parameters,
                    transaction,
                    cancellationToken: cancellationToken)).ConfigureAwait(false);
                deleted = await connection.ExecuteAsync(new CommandDefinition(
                    "DELETE FROM menu_element WHERE menu_element_id = @ElementId", parameters, transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
                if (deleted > 0)
                {
                    await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                }
            }

            if (deleted == 0)
            {
                throw new StudioRecordNotFoundException($"The menu element {menuElementId} does not exist.");
            }
        }

        /// <summary>Adds an element. An empty id lets the database generate it.</summary>
        public async Task<MenuElement> AddElementAsync(MenuElement element, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await InsertElementAsync(connection, null, element, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Lists the elements of every menu page of a project.</summary>
        public Task<List<MenuElement>> ListElementsForProjectAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {ElementColumns} FROM menu_element WHERE menu_page_id IN (SELECT p.menu_page_id FROM menu_page p "
                + "JOIN menu m ON m.menu_id = p.menu_id WHERE m.project_id = @ProjectId) ORDER BY menu_page_id, element_name",
                new { ProjectId = projectId },
                MapElement,
                cancellationToken);
        }

        internal static async Task<Menu> InsertMenuAsync(DbConnection connection, DbTransaction? transaction, Menu menu, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(menu);
            Menu? inserted = await QuerySingleOrDefaultAsync(
                connection,
                transaction,
                "INSERT INTO menu (menu_id, project_id, menu_name, menu_kind, background_asset_id, music_asset_id, loop_duration_ms, settings) "
                + "VALUES (coalesce(@Id, gen_random_uuid()), @ProjectId, @MenuName, @MenuKind, @BackgroundAssetId, @MusicAssetId, @LoopDurationMs, "
                + $"CAST(@SettingsJson AS jsonb)) RETURNING {Columns}",
                MenuParameters(menu),
                MapMenu,
                cancellationToken).ConfigureAwait(false);
            return inserted!;
        }

        internal static async Task<MenuPage> InsertPageAsync(DbConnection connection, DbTransaction? transaction, MenuPage page, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(page);
            MenuPage? inserted = await QuerySingleOrDefaultAsync(
                connection,
                transaction,
                "INSERT INTO menu_page (menu_page_id, menu_id, page_number, page_name, background_asset_id, default_element_id, settings) "
                + "VALUES (coalesce(@Id, gen_random_uuid()), @MenuId, @PageNumber, @PageName, @BackgroundAssetId, @DefaultElementId, "
                + $"CAST(@SettingsJson AS jsonb)) RETURNING {PageColumns}",
                new
                {
                    Id = IdOrNull(page.MenuPageId),
                    page.MenuId,
                    page.PageNumber,
                    page.PageName,
                    page.BackgroundAssetId,
                    page.DefaultElementId,
                    page.SettingsJson,
                },
                MapPage,
                cancellationToken).ConfigureAwait(false);
            return inserted!;
        }

        internal static async Task<MenuElement> InsertElementAsync(DbConnection connection, DbTransaction? transaction, MenuElement element, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(element);
            MenuElement? inserted = await QuerySingleOrDefaultAsync(
                connection,
                transaction,
                "INSERT INTO menu_element (menu_element_id, menu_page_id, element_kind, element_name, x, y, width, height, z_order, label_text, "
                + "style, normal_asset_id, selected_asset_id, activated_asset_id, up_element_id, down_element_id, left_element_id, right_element_id, "
                + "action, is_auto_action) VALUES (coalesce(@Id, gen_random_uuid()), @MenuPageId, @ElementKind, @ElementName, @X, @Y, @Width, @Height, "
                + "@ZOrder, @LabelText, CAST(@StyleJson AS jsonb), @NormalAssetId, @SelectedAssetId, @ActivatedAssetId, @UpElementId, @DownElementId, "
                + $"@LeftElementId, @RightElementId, CAST(@ActionJson AS jsonb), @IsAutoAction) RETURNING {ElementColumns}",
                new
                {
                    Id = IdOrNull(element.MenuElementId),
                    element.MenuPageId,
                    ElementKind = StudioEnumNames.ToName(element.ElementKind),
                    element.ElementName,
                    element.X,
                    element.Y,
                    element.Width,
                    element.Height,
                    element.ZOrder,
                    element.LabelText,
                    element.StyleJson,
                    element.NormalAssetId,
                    element.SelectedAssetId,
                    element.ActivatedAssetId,
                    element.UpElementId,
                    element.DownElementId,
                    element.LeftElementId,
                    element.RightElementId,
                    element.ActionJson,
                    element.IsAutoAction,
                },
                MapElement,
                cancellationToken).ConfigureAwait(false);
            return inserted!;
        }

        internal static Menu MapMenu(StudioRow row)
        {
            return new Menu
            {
                MenuId = row.Guid("menu_id"),
                ProjectId = row.Guid("project_id"),
                MenuName = row.String("menu_name"),
                MenuKind = row.Enum<MenuKind>("menu_kind"),
                BackgroundAssetId = row.NullableGuid("background_asset_id"),
                MusicAssetId = row.NullableGuid("music_asset_id"),
                LoopDuration = row.NullableTimecode("loop_duration_ms"),
                SettingsJson = row.String("settings"),
                RowVersion = row.Int32("row_version"),
                Audit = row.Audit(),
            };
        }

        internal static MenuPage MapPage(StudioRow row)
        {
            return new MenuPage
            {
                MenuPageId = row.Guid("menu_page_id"),
                MenuId = row.Guid("menu_id"),
                PageNumber = row.Int32("page_number"),
                PageName = row.String("page_name"),
                BackgroundAssetId = row.NullableGuid("background_asset_id"),
                DefaultElementId = row.NullableGuid("default_element_id"),
                SettingsJson = row.String("settings"),
                Audit = row.Audit(),
            };
        }

        internal static MenuElement MapElement(StudioRow row)
        {
            return new MenuElement
            {
                MenuElementId = row.Guid("menu_element_id"),
                MenuPageId = row.Guid("menu_page_id"),
                ElementKind = row.Enum<MenuElementKind>("element_kind"),
                ElementName = row.String("element_name"),
                X = row.Int32("x"),
                Y = row.Int32("y"),
                Width = row.Int32("width"),
                Height = row.Int32("height"),
                ZOrder = row.Int32("z_order"),
                LabelText = row.NullableString("label_text"),
                StyleJson = row.String("style"),
                NormalAssetId = row.NullableGuid("normal_asset_id"),
                SelectedAssetId = row.NullableGuid("selected_asset_id"),
                ActivatedAssetId = row.NullableGuid("activated_asset_id"),
                UpElementId = row.NullableGuid("up_element_id"),
                DownElementId = row.NullableGuid("down_element_id"),
                LeftElementId = row.NullableGuid("left_element_id"),
                RightElementId = row.NullableGuid("right_element_id"),
                ActionJson = row.NullableString("action"),
                IsAutoAction = row.Boolean("is_auto_action"),
                Audit = row.Audit(),
            };
        }

        private static object MenuParameters(Menu menu)
        {
            return new
            {
                Id = IdOrNull(menu.MenuId),
                menu.MenuId,
                menu.ProjectId,
                menu.MenuName,
                MenuKind = StudioEnumNames.ToName(menu.MenuKind),
                menu.BackgroundAssetId,
                menu.MusicAssetId,
                LoopDurationMs = menu.LoopDuration?.TotalMilliseconds,
                menu.SettingsJson,
                menu.RowVersion,
            };
        }
    }
}
