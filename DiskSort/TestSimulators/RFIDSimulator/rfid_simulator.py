#!/usr/bin/env python3
"""
RFID读写器模拟器 - 使用Modbus TCP协议
模拟RFID读写器的Modbus TCP通信
"""

import argparse
import sys
import time
from datetime import datetime

try:
    from pymodbus.server.sync import StartTcpServer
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
        
    def run(self):
        """启动RFID模拟器"""
        print("=" * 50)
        print(f"  {self.name} 模拟器 (Modbus TCP)")
        print("=" * 50)
        print()
        
        # 创建数据存储
        # DI: Discrete Inputs (离散输入)
        # CO: Coils (线圈)
        # HR: Holding Registers (保持寄存器)
        # IR: Input Registers (输入寄存器)
        store = ModbusSlaveContext(
            di=ModbusSequentialDataBlock(0, [0] * 100),
            co=ModbusSequentialDataBlock(0, [0] * 100),
            hr=ModbusSequentialDataBlock(0, [0] * 100),
            ir=ModbusSequentialDataBlock(0, [0] * 100)
        )
        
        context = ModbusServerContext(slaves=store, single=True)
        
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
        print("  - Discrete Inputs:   100 个")
        print("  - Coils:             100 个")
        print("  - Holding Registers: 100 个")
        print("  - Input Registers:   100 个")
        print()
        print("提示: 按 Ctrl+C 停止服务器")
        print()
        
        try:
            # 启动服务器
            StartTcpServer(
                context,
                identity=identity,
                address=("127.0.0.1", self.port)
            )
        except KeyboardInterrupt:
            print()
            print(f"{self.name} 模拟器已停止")
        except Exception as e:
            print(f"✗ 启动失败: {e}")
            sys.exit(1)


def main():
    """主函数"""
    parser = argparse.ArgumentParser(description='RFID读写器模拟器 (Modbus TCP)')
    parser.add_argument('--port', type=int, default=10502,
                        help='监听端口 (默认: 10502)')
    parser.add_argument('--name', type=str, default='RFID1',
                        help='设备名称 (默认: RFID1)')
    
    args = parser.parse_args()
    
    simulator = RFIDSimulator(port=args.port, name=args.name)
    simulator.run()


if __name__ == '__main__':
    main()
