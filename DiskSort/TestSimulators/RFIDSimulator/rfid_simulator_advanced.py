#!/usr/bin/env python3
"""
RFID读写器高级模拟器 - 支持设置和发送示例数据
使用Modbus TCP协议模拟RFID读写器
"""

import argparse
import sys
import struct
from datetime import datetime
from threading import Thread, Lock

try:
    from pymodbus.server.sync import StartTcpServer, StopServer
    from pymodbus.datastore import ModbusSlaveContext, ModbusServerContext
    from pymodbus.datastore import ModbusSequentialDataBlock
    from pymodbus.device import ModbusDeviceIdentification
except ImportError:
    print("错误: 需要安装 pymodbus 库")
    print("请运行: pip install pymodbus")
    sys.exit(1)


class RFIDSimulator:
    """RFID读写器模拟器"""
    
    def __init__(self, port=10502, name="RFID1"):
        self.port = port
        self.name = name
        self.context = None
        self.data_lock = Lock()
        
    def run(self):
        """启动RFID模拟器"""
        print("=" * 60)
        print(f"  {self.name} 高级模拟器 (Modbus TCP)")
        print("=" * 60)
        print()
        
        # 创建数据存储（保持寄存器，200个寄存器 = 400字节）
        store = ModbusSlaveContext(
            di=ModbusSequentialDataBlock(0, [0] * 100),
            co=ModbusSequentialDataBlock(0, [0] * 100),
            hr=ModbusSequentialDataBlock(0, [0] * 200),  # 保持寄存器
            ir=ModbusSequentialDataBlock(0, [0] * 100)
        )
        
        self.context = ModbusServerContext(slaves=store, single=True)
        
        # 设备标识
        identity = ModbusDeviceIdentification()
        identity.VendorName = 'RFID Simulator'
        identity.ProductCode = 'SIM'
        identity.VendorUrl = 'http://localhost'
        identity.ProductName = self.name
        identity.ModelName = 'RFID-SIM-001'
        identity.MajorMinorRevision = '1.0.0'
        
        print(f"✓ {self.name} 模拟器已启动")
        print(f"  监听地址: 127.0.0.1:{self.port}")
        print(f"  Slave ID: 1")
        print()
        print("数据存储:")
        print("  - 保持寄存器: 200 个 (0-199)")
        print()
        print("可用命令:")
        print("  set <offset> <gear> <qty> <device_id>  - 设置RFID数据")
        print("  show <offset>                          - 显示指定偏移的数据")
        print("  example1                               - 加载工位一示例数据")
        print("  example2                               - 加载工位二示例数据")
        print("  example3                               - 加载工位三示例数据")
        print("  clear                                  - 清除所有数据")
        print("  help                                   - 显示帮助")
        print("  quit                                   - 退出")
        print()
        
        # 启动命令行界面线程
        cmd_thread = Thread(target=self.command_loop, daemon=True)
        cmd_thread.start()
        
        try:
            # 启动服务器
            StartTcpServer(
                self.context,
                identity=identity,
                address=("127.0.0.1", self.port)
            )
        except KeyboardInterrupt:
            print()
            print(f"{self.name} 模拟器已停止")
        except Exception as e:
            print(f"✗ 启动失败: {e}")
            sys.exit(1)
    
    def command_loop(self):
        """命令行循环"""
        while True:
            try:
                cmd = input(f"{self.name}> ").strip().lower()
                
                if not cmd:
                    continue
                
                parts = cmd.split()
                command = parts[0]
                
                if command == "quit" or command == "exit":
                    print("正在退出...")
                    sys.exit(0)
                
                elif command == "help" or command == "?":
                    self.show_help()
                
                elif command == "set":
                    if len(parts) >= 5:
                        offset = int(parts[1])
                        gear = int(parts[2])
                        qty = int(parts[3])
                        device_id = parts[4]
                        self.set_rfid_data(offset, gear, qty, device_id)
                    else:
                        print("用法: set <offset> <gear> <qty> <device_id>")
                
                elif command == "show":
                    if len(parts) >= 2:
                        offset = int(parts[1])
                        self.show_data(offset)
                    else:
                        print("用法: show <offset>")
                
                elif command == "example1":
                    self.load_example_station1()
                
                elif command == "example2":
                    self.load_example_station2()
                
                elif command == "example3":
                    self.load_example_station3()
                
                elif command == "clear":
                    self.clear_all_data()
                
                else:
                    print(f"未知命令: {command}")
                    print("输入 'help' 查看可用命令")
            
            except KeyboardInterrupt:
                print()
                print("正在退出...")
                sys.exit(0)
            except Exception as e:
                print(f"错误: {e}")
    
    def set_rfid_data(self, offset, gear_number, quantity, device_id):
        """
        设置RFID数据
        
        数据格式（从offset开始）:
        - offset+0: 挡位号 (1字节)
        - offset+1: 数量 (1字节)
        - offset+2~7: 保留 (6字节)
        - offset+8~17: 设备ID (10字节ASCII)
        """
        with self.data_lock:
            try:
                slave_id = 0x00
                fx = 3  # 保持寄存器
                
                # 准备数据（20字节）
                data = bytearray(20)
                data[0] = gear_number & 0xFF
                data[1] = quantity & 0xFF
                # offset+2~7 保留为0
                # offset+8~17 设备ID
                device_id_bytes = device_id.encode('ascii')[:10].ljust(10, b'\0')
                data[8:18] = device_id_bytes
                
                # 转换为寄存器值（每个寄存器2字节，大端序）
                registers = []
                for i in range(0, len(data), 2):
                    reg_value = (data[i] << 8) | data[i + 1]
                    registers.append(reg_value)
                
                # 写入保持寄存器
                # 计算起始寄存器地址（字节偏移/2）
                start_reg = offset // 2
                
                # 获取数据存储
                store = self.context[slave_id].store[fx]
                
                # 写入寄存器
                for i, reg_value in enumerate(registers):
                    store.setValues(start_reg + i, [reg_value])
                
                print(f"✓ 已设置RFID数据:")
                print(f"  偏移: {offset}")
                print(f"  挡位号: {gear_number}")
                print(f"  数量: {quantity}")
                print(f"  设备ID: {device_id}")
                
            except Exception as e:
                print(f"✗ 设置数据失败: {e}")
    
    def show_data(self, offset):
        """显示指定偏移的数据"""
        with self.data_lock:
            try:
                slave_id = 0x00
                fx = 3  # 保持寄存器
                
                # 读取20字节（10个寄存器）
                start_reg = offset // 2
                store = self.context[slave_id].store[fx]
                registers = store.getValues(start_reg, 10)
                
                # 转换为字节
                data = bytearray()
                for reg in registers:
                    data.append((reg >> 8) & 0xFF)
                    data.append(reg & 0xFF)
                
                # 解析数据
                gear_number = data[0]
                quantity = data[1]
                device_id = data[8:18].decode('ascii', errors='ignore').rstrip('\0')
                
                print(f"偏移 {offset} 的数据:")
                print(f"  挡位号: {gear_number}")
                print(f"  数量: {quantity}")
                print(f"  设备ID: {device_id}")
                print(f"  原始数据: {data.hex()}")
                
            except Exception as e:
                print(f"✗ 读取数据失败: {e}")
    
    def load_example_station1(self):
        """加载工位一示例数据（偏移2）"""
        print("加载工位一示例数据...")
        self.set_rfid_data(
            offset=2,
            gear_number=5,
            quantity=100,
            device_id="DEV001"
        )
    
    def load_example_station2(self):
        """加载工位二示例数据（偏移42）"""
        print("加载工位二示例数据...")
        self.set_rfid_data(
            offset=42,
            gear_number=8,
            quantity=150,
            device_id="DEV002"
        )
    
    def load_example_station3(self):
        """加载工位三示例数据（4个位置）"""
        print("加载工位三示例数据...")
        # 位置1: offset=142
        self.set_rfid_data(142, 3, 80, "DEV003-P1")
        # 位置2: offset=102
        self.set_rfid_data(102, 6, 90, "DEV003-P2")
        # 位置3: offset=62
        self.set_rfid_data(62, 9, 110, "DEV003-P3")
        # 位置4: offset=22
        self.set_rfid_data(22, 12, 120, "DEV003-P4")
        print("✓ 已加载工位三所有位置的数据")
    
    def clear_all_data(self):
        """清除所有数据"""
        with self.data_lock:
            try:
                slave_id = 0x00
                fx = 3  # 保持寄存器
                store = self.context[slave_id].store[fx]
                
                # 清零所有寄存器
                for i in range(200):
                    store.setValues(i, [0])
                
                print("✓ 已清除所有数据")
                
            except Exception as e:
                print(f"✗ 清除数据失败: {e}")
    
    def show_help(self):
        """显示帮助信息"""
        print()
        print("可用命令:")
        print("  set <offset> <gear> <qty> <device_id>")
        print("      设置RFID数据")
        print("      示例: set 2 5 100 DEV001")
        print()
        print("  show <offset>")
        print("      显示指定偏移的数据")
        print("      示例: show 2")
        print()
        print("  example1")
        print("      加载工位一示例数据 (offset=2, gear=5, qty=100, id=DEV001)")
        print()
        print("  example2")
        print("      加载工位二示例数据 (offset=42, gear=8, qty=150, id=DEV002)")
        print()
        print("  example3")
        print("      加载工位三示例数据 (4个位置)")
        print()
        print("  clear")
        print("      清除所有数据")
        print()
        print("  help, ?")
        print("      显示此帮助")
        print()
        print("  quit, exit")
        print("      退出程序")
        print()
        print("数据格式说明:")
        print("  - offset+0: 挡位号 (1字节)")
        print("  - offset+1: 数量 (1字节)")
        print("  - offset+2~7: 保留 (6字节)")
        print("  - offset+8~17: 设备ID (10字节ASCII)")
        print()


def main():
    """主函数"""
    parser = argparse.ArgumentParser(description='RFID读写器高级模拟器 (Modbus TCP)')
    parser.add_argument('--port', type=int, default=10502,
                        help='监听端口 (默认: 10502)')
    parser.add_argument('--name', type=str, default='RFID1',
                        help='设备名称 (默认: RFID1)')
    
    args = parser.parse_args()
    
    simulator = RFIDSimulator(port=args.port, name=args.name)
    simulator.run()


if __name__ == '__main__':
    main()
