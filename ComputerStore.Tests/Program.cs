using ComputerStore.Core;
using ComputerStore.Data;
using Microsoft.EntityFrameworkCore;
var (hash,salt)=PasswordHelper.HashPassword("SecretPassword@123");
if(!PasswordHelper.VerifyPassword("SecretPassword@123",hash,salt)||PasswordHelper.VerifyPassword("wrong",hash,salt)||Convert.FromBase64String(salt).Length!=32) throw new Exception("Password hashing failed");
using var db=new ComputerStoreContext(new DbContextOptionsBuilder<ComputerStoreContext>().UseSqlServer("Server=localhost;Database=Test;Integrated Security=True;TrustServerCertificate=True").Options);
var model=db.Model;
if(model.GetEntityTypes().Count()!=12) throw new Exception("Expected 12 entities");
foreach(var pair in new[]{(typeof(ChiTietDonHang),"MaDh"),(typeof(ChiTietPhieuNhap),"MaPn"),(typeof(ThanhToan),"MaDh")}) if(!model.FindEntityType(pair.Item1)!.GetForeignKeys().Any(f=>f.Properties.Count==1&&f.Properties[0].Name==pair.Item2)) throw new Exception("Missing foreign key "+pair.Item2);
Console.WriteLine("PASS: password verification, salt length, 12 entities and order/import/payment foreign keys.");
if(args.Contains("--integration")) {
 var connection=Environment.GetEnvironmentVariable("COMPUTERSTORE_TEST_CONNECTION") ?? throw new Exception("Set COMPUTERSTORE_TEST_CONNECTION to an isolated SQL Server database.");
 await using var testDb=new ComputerStoreContext(new DbContextOptionsBuilder<ComputerStoreContext>().UseSqlServer(connection).Options);
 await DbInitializer.SeedAsync(testDb);
 var admin=await testDb.NguoiDungs.SingleAsync(x=>x.VaiTro=="Admin"); var customer=await testDb.NguoiDungs.SingleAsync(x=>x.VaiTro=="KhachHang");var p=await testDb.SanPhams.FirstAsync(x=>x.SoLuongTon>=2);var initial=p.SoLuongTon;var svc=new ComputerStore.Services.OrderService(testDb,new ComputerStore.Services.VoucherService(testDb));
 var order=await svc.CreateCustomerOrderAsync(customer.MaNd,new[]{new ComputerStore.Services.Line(p.MaSp,2)},"Địa chỉ kiểm thử","TienMat","Giao buổi sáng");if(order.GhiChu!="Giao buổi sáng")throw new Exception("Order note was not saved"); await testDb.Entry(order).ReloadAsync(); if(order.GhiChu!="Giao buổi sáng")throw new Exception("Order note was not persisted");if(p.SoLuongTon!=initial||order.TrangThai!="ChoThanhToan")throw new Exception("Order must not change stock");
 await svc.ProcessPaymentAsync(admin.MaNd,order.MaDh);if(p.SoLuongTon!=initial-2||order.TrangThai!="HoanTat")throw new Exception("Payment failed to update stock");
 bool duplicateRejected=false;try{await svc.ProcessPaymentAsync(admin.MaNd,order.MaDh);}catch(InvalidOperationException){duplicateRejected=true;}if(!duplicateRejected)throw new Exception("Duplicate payment accepted");
 var supplier=await testDb.NhaCungCaps.FirstAsync();var oldCost=p.GiaVon;var oldStock=p.SoLuongTon;await new ComputerStore.Services.InventoryService(testDb).ImportAsync(admin.MaNd,supplier.MaNcc,new[]{new ComputerStore.Services.Line(p.MaSp,5,14000000)});if(p.SoLuongTon!=oldStock+5||p.GiaVon!=Math.Round((oldCost*oldStock+5*14000000m)/(oldStock+5),2))throw new Exception("Weighted average import failed");
 Console.WriteLine("PASS: SQL Server order placement, payment, duplicate rejection and weighted-average import.");
 // Pending orders reserve stock and voucher slots; cancellation releases both.
 var fresh=await testDb.SanPhams.FirstAsync(x=>x.SoLuongTon>0); var avail=fresh.SoLuongTon;
 var pendingOrder=await svc.CreateCustomerOrderAsync(customer.MaNd,new[]{new ComputerStore.Services.Line(fresh.MaSp,avail)},"Địa chỉ","TienMat");
 if(await new ComputerStore.Services.ProductService(testDb).AvailableStockAsync(fresh.MaSp)!=0)throw new Exception("Available stock includes reserved items");
 bool stockRejected=false; try { await svc.CreateCustomerOrderAsync(customer.MaNd,new[]{new ComputerStore.Services.Line(fresh.MaSp,1)},"Địa chỉ","TienMat"); } catch(InvalidOperationException) { stockRejected=true; }
 if(!stockRejected) throw new Exception("Pending order did not reserve stock");
 await svc.CancelAsync(customer.MaNd,pendingOrder.MaDh);
 if(await new ComputerStore.Services.ProductService(testDb).AvailableStockAsync(fresh.MaSp)!=avail)throw new Exception("Available stock was not restored after cancellation");
 var transfer=await svc.CreateCustomerOrderAsync(customer.MaNd,new[]{new ComputerStore.Services.Line(fresh.MaSp,1)},"Địa chỉ","ChuyenKhoan");
 await svc.ProcessPaymentAsync(admin.MaNd,transfer.MaDh,true);
 bool cancelRejected=false; try { await svc.CancelAsync(customer.MaNd,transfer.MaDh); } catch(InvalidOperationException) { cancelRejected=true; }
 if(!cancelRejected) throw new Exception("Pending reconciliation cancellation accepted");
 await svc.ProcessPaymentAsync(admin.MaNd,transfer.MaDh);
 var card=await svc.CreateCustomerOrderAsync(customer.MaNd,new[]{new ComputerStore.Services.Line(fresh.MaSp,1)},"Địa chỉ","The");
 await svc.ProcessPaymentAsync(admin.MaNd,card.MaDh,true);
 await testDb.Entry(card).Collection(x=>x.ThanhToans).LoadAsync();
 if(card.PhuongThucThanhToan!="The"||!card.ThanhToans.Any(x=>x.TrangThai=="ChoDoiSoat"))throw new Exception("Card reconciliation was not recorded");
 await svc.ProcessPaymentAsync(admin.MaNd,card.MaDh);
 if(card.TrangThai!="HoanTat"||!card.ThanhToans.Any(x=>x.TrangThai=="ThanhCong"))throw new Exception("Card payment was not completed");
 var k=await testDb.KhachHangs.SingleAsync(x=>x.MaNd==customer.MaNd);
 var (newHash,newSalt)=PasswordHelper.HashPassword("test123");
 var other=new KhachHang { HoTen="Test", Sdt="test-delete-unique", NguoiDung=new NguoiDung { HoTen="Test", Sdt="test-delete-unique", Email="test-delete-unique@example.test", MatKhauHash=newHash, MatKhauSalt=newSalt }};
 testDb.KhachHangs.Add(other);await testDb.SaveChangesAsync();
 bool deleteRejected=false; try { await new ComputerStore.Services.CustomerService(testDb).DeleteAsync(admin.MaNd,other.MaKh); } catch(InvalidOperationException) { deleteRejected=true; }
 if(!deleteRejected) throw new Exception("Linked customer deletion accepted");
 bool validationRejected=false; try { await new ComputerStore.Services.AuthService(testDb).RegisterCustomerAsync("", "test@example.test", "123", "test123", null); } catch(InvalidOperationException) { validationRejected=true; }
 if(!validationRejected) throw new Exception("Invalid registration accepted");
 Console.WriteLine("PASS: stock reservation, release on cancellation, reconciliation cancellation, linked customer protection and registration validation.");
 foreach(var voucher in await testDb.KhuyenMais.ToListAsync()) voucher.TrangThai=false;
 var limited=new KhuyenMai { MaCode="LIMITEDTEST", TenKm="Test", TyLeGiam=10, SoLuong=1, NgayBatDau=DateTime.Now.AddDays(-1), NgayKetThuc=DateTime.Now.AddDays(1) }; testDb.KhuyenMais.Add(limited); await testDb.SaveChangesAsync();
 var first=await svc.CreateCustomerOrderAsync(customer.MaNd,new[]{new ComputerStore.Services.Line(fresh.MaSp,1)},"Địa chỉ","TienMat");
 var second=await svc.CreateCustomerOrderAsync(customer.MaNd,new[]{new ComputerStore.Services.Line(fresh.MaSp,1)},"Địa chỉ","TienMat");
 if(first.MaKm!=limited.MaKm||second.MaKm!=null)throw new Exception("Voucher reservation failed");
 await svc.CancelAsync(customer.MaNd,first.MaDh); await svc.CancelAsync(customer.MaNd,second.MaDh);
 var third=await svc.CreateCustomerOrderAsync(customer.MaNd,new[]{new ComputerStore.Services.Line(fresh.MaSp,1)},"Địa chỉ","TienMat");
 if(third.MaKm!=limited.MaKm)throw new Exception("Voucher was not released");
 var costBefore=fresh.GiaVon; fresh.GiaVon=costBefore+500; await testDb.SaveChangesAsync(); await svc.ProcessPaymentAsync(admin.MaNd,third.MaDh);
 if(third.ChiTiet.Single().GiaVon!=fresh.GiaVon)throw new Exception("Cost was not recorded at payment");
 third.NgayDat=DateTime.Today.AddDays(-5); await testDb.SaveChangesAsync();
 var report=await new ComputerStore.Services.ReportService(testDb).CompletedAsync(DateTime.Today,DateTime.Today);
 if(!report.Any(o=>o.MaDh==third.MaDh))throw new Exception("Report did not use payment date");
 Console.WriteLine("PASS: voucher reservation and release, sale-time cost and payment-date reporting.");


}


if(args.Contains("--concurrency")) {
 var connection=Environment.GetEnvironmentVariable("COMPUTERSTORE_TEST_CONNECTION") ?? throw new Exception("Missing test connection");
 var options=new DbContextOptionsBuilder<ComputerStoreContext>().UseSqlServer(connection).Options;
 await using var setup=new ComputerStoreContext(options); await DbInitializer.SeedAsync(setup);
 var admin=await setup.NguoiDungs.FirstAsync(x=>x.VaiTro=="Admin"); var customer=await setup.NguoiDungs.FirstAsync(x=>x.VaiTro=="KhachHang"); var p=await setup.SanPhams.FirstAsync(); p.SoLuongTon=1; foreach(var v in await setup.KhuyenMais.ToListAsync())v.TrangThai=false; await setup.SaveChangesAsync();
 var gate=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
 async Task<string> TryOrder() { await using var ctx=new ComputerStoreContext(options); await gate.Task; try { await new ComputerStore.Services.OrderService(ctx,new ComputerStore.Services.VoucherService(ctx)).CreateCustomerOrderAsync(customer.MaNd,new[]{new ComputerStore.Services.Line(p.MaSp,1)},"Test","TienMat"); return "success"; } catch(Exception ex) { return ex.GetType().Name+": "+ex.Message.Split('\n')[0]; } }
 var tasks=Enumerable.Range(0,2).Select(_=>TryOrder()).ToArray(); gate.SetResult(); var outcomes=await Task.WhenAll(tasks); Console.WriteLine("Concurrent orders: "+string.Join(" | ",outcomes));
 var reserved=await setup.ChiTietDonHangs.Where(d=>d.MaSp==p.MaSp&&setup.DonHangs.Any(o=>o.MaDh==d.MaDh&&o.TrangThai=="ChoThanhToan")).SumAsync(d=>d.SoLuong);
 Console.WriteLine($"Concurrent invariant: reserved={reserved}, stock={p.SoLuongTon}"); if(reserved>p.SoLuongTon||outcomes.Count(x=>x=="success")!=1)throw new Exception("Concurrent reservation invariant failed");
}
