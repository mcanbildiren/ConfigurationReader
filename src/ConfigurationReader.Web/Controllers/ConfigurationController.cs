using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ConfigurationReader.Web.Data;
using ConfigurationReader.Web.Models;
using ConfigurationReader.Web.Services;

namespace ConfigurationReader.Web.Controllers
{
    public class ConfigurationController : Controller
    {
        private readonly ConfigurationDbContext _context;
        private readonly RabbitMqPublisher _rabbitMqPublisher;

        public ConfigurationController(ConfigurationDbContext context, RabbitMqPublisher rabbitMqPublisher)
        {
            _context = context;
            _rabbitMqPublisher = rabbitMqPublisher;
        }

        public async Task<IActionResult> Index()
        {
            var configurations = await _context.ConfigurationItems
                .OrderByDescending(c => c.UpdatedAt)
                .ToListAsync();

            var viewModels = configurations.Select(c => new ConfigurationItemViewModel
            {
                Id = c.Id,
                ApplicationName = c.ApplicationName,
                Name = c.Name,
                Value = c.Value,
                Type = c.Type,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            }).ToList();
            return View(viewModels);
        }

        public IActionResult Create()
        {
            return View(new ConfigurationItemViewModel
            {
                IsActive = true,
                Type = "string"
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ConfigurationItemViewModel model)
        {
            if (ModelState.IsValid)
            {
                var exists = await _context.ConfigurationItems
                    .AnyAsync(c => c.ApplicationName == model.ApplicationName && c.Name == model.Name);

                if (exists)
                {
                    ModelState.AddModelError("", $"'{model.ApplicationName}' uygulaması için '{model.Name}' configuration'ı zaten mevcut");
                    return View(model);
                }

                var item = new ConfigurationItem
                {
                    ApplicationName = model.ApplicationName,
                    Name = model.Name,
                    Value = model.Value,
                    Type = model.Type,
                    IsActive = model.IsActive,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.ConfigurationItems.Add(item);
                await _context.SaveChangesAsync();

                _rabbitMqPublisher.PublishConfigurationChanged(model.ApplicationName, "Created");

                TempData["SuccessMessage"] = "Configuration başarıyla oluşturuldu! Cache anında güncellenecek.";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var item = await _context.ConfigurationItems.FindAsync(id);
            if (item == null)
            {
                return NotFound();
            }

            var model = new ConfigurationItemViewModel
            {
                Id = item.Id,
                ApplicationName = item.ApplicationName,
                Name = item.Name,
                Value = item.Value,
                Type = item.Type,
                IsActive = item.IsActive,
                CreatedAt = item.CreatedAt,
                UpdatedAt = item.UpdatedAt
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ConfigurationItemViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var item = await _context.ConfigurationItems.FindAsync(id);
                    if (item == null)
                    {
                        return NotFound();
                    }

                    var duplicateExists = await _context.ConfigurationItems
                        .AnyAsync(c => c.ApplicationName == model.ApplicationName 
                                    && c.Name == model.Name 
                                    && c.Id != id);

                    if (duplicateExists)
                    {
                        ModelState.AddModelError("", $"'{model.ApplicationName}' uygulaması için '{model.Name}' configuration'ı zaten mevcut");
                        return View(model);
                    }

                    item.ApplicationName = model.ApplicationName;
                    item.Name = model.Name;
                    item.Value = model.Value;
                    item.Type = model.Type;
                    item.IsActive = model.IsActive;
                    item.UpdatedAt = DateTime.UtcNow;

                    _context.Update(item);
                    await _context.SaveChangesAsync();

                    _rabbitMqPublisher.PublishConfigurationChanged(model.ApplicationName, "Updated");

                    TempData["SuccessMessage"] = "Configuration başarıyla güncellendi! Cache anında güncellenecek.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await ConfigurationItemExists(model.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.ConfigurationItems.FindAsync(id);
            if (item == null)
            {
                return NotFound();
            }

            var applicationName = item.ApplicationName;
            
            _context.ConfigurationItems.Remove(item);
            await _context.SaveChangesAsync();

            _rabbitMqPublisher.PublishConfigurationChanged(applicationName, "Deleted");

            TempData["SuccessMessage"] = "Configuration başarıyla silindi! Cache anında güncellenecek.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> ConfigurationItemExists(int id)
        {
            return await _context.ConfigurationItems.AnyAsync(e => e.Id == id);
        }
    }
}

