using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System;
using BankSystem.Models;
namespace BankSystem.Data;

public class BankStore
{
    public List<Client> Clients { get; set; } = new();
    public List<Manager> Managers { get; set; } = new();
    public List<Administrator> Administrators { get; set; } = new();
    public List<StaffNumberEntry> StaffNumberPool { get; set; } = new();
}