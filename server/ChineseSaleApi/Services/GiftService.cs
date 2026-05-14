using ChineseSaleApi.Dto;
using ChineseSaleApi.Models;
using ChineseSaleApi.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace ChineseSaleApi.Services
{
    public class GiftService : IGiftService
    {
        private const string GiftsCacheKey = "Gifts_All";
        private readonly IGiftRepository _repo;
        private readonly IDistributedCache _cache;
        private readonly IConfiguration _configuration;

        public GiftService(IGiftRepository repo, IDistributedCache cache, IConfiguration configuration)
        {
            _repo = repo;
            _cache = cache;
            _configuration = configuration;
        }

        public async Task<List<GiftDto>> GetAllGiftsAsync()
        {
            var cached = await _cache.GetStringAsync(GiftsCacheKey);
            if (!string.IsNullOrEmpty(cached))
            {
                try
                {
                    var cachedList = JsonSerializer.Deserialize<List<GiftDto>>(cached);
                    if (cachedList != null)
                        return cachedList;
                }
                catch
                {
                    // ignore deserialization errors and continue to reload cache
                }
            }

            var gifts = await _repo.GetAllGiftsAsync();
            var result = gifts.Select(d => new GiftDto
            {
                Name = d.Name,
                TicketCost = d.TicketCost,
                Description = d.Description,
                PictureUrl = d.PictureUrl,
                Id = d.Id,
                Category = new CategoryDto
                {
                    Id = d.Category?.Id ?? 0,
                    Name = d.Category?.Name ?? string.Empty
                },
                Donor = new DonorDto
                {
                    Id = d.Donor?.Id ?? 0,
                    Name = d.Donor?.Name ?? string.Empty,
                    Email = d.Donor?.Email ?? string.Empty
                }
            }).ToList();

            var ttlMinutes = _configuration.GetValue<int?>("CacheSettings:RedisTTLMinutes") ?? 10;
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(ttlMinutes)
            };

            var serialized = JsonSerializer.Serialize(result);
            await _cache.SetStringAsync(GiftsCacheKey, serialized, options);

            return result;
        }

        public async Task AddGiftAsync(AddGiftDto giftDto)
        {
            if (!await _repo.DonorExistsAsync(giftDto.DonorId))
                throw new KeyNotFoundException("Donor not found");

            if (!await _repo.CategoryExistsAsync(giftDto.CategoryId))
                throw new KeyNotFoundException("Category not found");

            var gift = new Gift
            {
                Name = giftDto.Name,
                TicketCost = giftDto.TicketCost,
                Description = giftDto.Description,
                CategoryId = giftDto.CategoryId,
                DonorId = giftDto.DonorId
            };

            await _repo.AddGiftAsync(gift);
            await _cache.RemoveAsync(GiftsCacheKey);
        }

        public async Task UpdateGiftAsync(int id, AddGiftDto giftDto)
        {
            var gift = await _repo.GetGiftByIdAsync(id);
            if (gift == null)
                throw new KeyNotFoundException($"Gift with ID {id} not found.");

            if (!await _repo.DonorExistsAsync(giftDto.DonorId))
                throw new KeyNotFoundException("Donor not found");

            if (!await _repo.CategoryExistsAsync(giftDto.CategoryId))
                throw new KeyNotFoundException("Category not found");

            gift.Name = giftDto.Name;
            gift.TicketCost = giftDto.TicketCost;
            gift.Description = giftDto.Description;
            gift.CategoryId = giftDto.CategoryId;
            gift.DonorId = giftDto.DonorId;

            await _repo.SaveChangesAsync();
            await _cache.RemoveAsync(GiftsCacheKey);
        }

        public async Task DeleteGiftByIdAsync(int id)
        {
            var exists = await _repo.GiftFindAsync(id);
            if (exists == null)
                throw new KeyNotFoundException($"Gift with ID {id} not found.");

            await _repo.DeleteGiftAsync(exists);
            await _cache.RemoveAsync(GiftsCacheKey);
        }

        public async Task AddPictureToGiftAsync(int giftId, IFormFile? picture)
        {
            var gift = await _repo.GiftFindAsync(giftId);

            if (gift == null)
                throw new KeyNotFoundException($"Gift with ID {giftId} not found.");

            if (picture == null || picture.Length == 0)
                throw new ArgumentException("No file uploaded.");

            var ext = Path.GetExtension(picture.FileName);
            var fileName = $"{Guid.NewGuid()}{ext}";

            var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
            Directory.CreateDirectory(folder);

            var fullPath = Path.Combine(folder, fileName);
            using var stream = new FileStream(fullPath, FileMode.Create);
            await picture.CopyToAsync(stream);

            var pictureUrl = $"/images/{fileName}";
            await _repo.AddPictureToGiftAsync(gift, pictureUrl);
        }

        public async Task<DonorDto> GetDonorByGiftIdAsync(int giftId)
        {
            var donor = await _repo.GetDonorByGiftIdAsync(giftId);
            if (donor == null)
                throw new KeyNotFoundException($"Donor for Gift ID {giftId} not found.");

            return new DonorDto
            {
                Name = donor.Name,
                Email = donor.Email
            };
        }

        public async Task<List<GiftDto>> SearchGiftsAsync(SearchGiftDto parameter)
        {
            var gifts = await _repo.SearchGiftsAsync(parameter);
            if (gifts == null || !gifts.Any())
                return new List<GiftDto>();

            return gifts.Select(d => new GiftDto
            {
                Name = d.Name,
                TicketCost = d.TicketCost,
                Description = d.Description,
                PictureUrl = d.PictureUrl,
                Id = d.Id,
                Category = new CategoryDto
                {
                    Id = d.Category?.Id ?? 0,
                    Name = d.Category?.Name ?? string.Empty
                },
                Donor = new DonorDto
                {
                    Id = d.Donor.Id,
                    Name = d.Donor.Name,
                    Email = d.Donor.Email
                }
            }).ToList();
        }
    }
}


