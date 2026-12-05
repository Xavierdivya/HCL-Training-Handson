
using System.ComponentModel.DataAnnotations;
using OrderService.API.Models;

namespace OrderService.API.DTOs;

public class UpdateOrderStatusRequest
{
    [EnumDataType(typeof(OrderStatus))]
    public OrderStatus Status { get; set; }
}
